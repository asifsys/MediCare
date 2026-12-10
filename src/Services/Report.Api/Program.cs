using FluentValidation;
using MassTransit;
using MediatR;
using MediCare.Common.Time;
using MediCare.Observability;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Report.Api.Features.Shared.Behaviours;
using Report.Api.Infrastructure;
using Report.Api.Infrastructure.Repositories;
using Report.Api.Infrastructure.Storage;
using Report.Api.Options;
using Serilog;
using Serilog.Formatting.Compact;
using StackExchange.Redis;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Swagger UI is enabled in Development for direct endpoint testing.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter the access token only. Swagger sends it as: Authorization: Bearer {token}."
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            }, Array.Empty<string>()
        }
    });
});

// ---------- Logging ---------------------------------------------------------
// Structured JSON logs go to the console and to Seq. The 'Service' property tells the services apart once
// logs from all of them are collected together.
builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "Report.Api")
    .WriteTo.Console(new CompactJsonFormatter())
    .WriteTo.Seq(ctx.Configuration["Seq:Url"] ?? "http://localhost:5341"));

// ---------- Database --------------------------------------------------------
// Fail at startup when the connection string is missing instead of failing on the first request.
var conn = builder.Configuration.GetConnectionString("ReportDb")
    ?? throw new InvalidOperationException("ConnectionStrings:ReportDb is missing.");

builder.Services.AddDbContext<ReportDbContext>(o =>
    o.UseSqlServer(conn, sql =>
        // Automatically retry transient SQL errors such as network blips or failovers.
        sql.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null)));

// ---------- Cross-cutting ---------------------------------------------------
builder.Services.AddSingleton<IClock, SystemClock>();

// ---------- Repositories + UoW ---------------------------------------------
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IReportReadRepository, ReportReadRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// ---------- Storage ---------------------------------------------------------
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection("Storage"));

// Choose where files are kept from configuration: local disk for development, Azure Blob Storage for
// production. No handler code changes.
var storageProvider = builder.Configuration["Storage:Provider"] ?? "Local";
if (storageProvider.Equals("Azure", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddSingleton<IFileStorage, AzureBlobFileStorage>();
else
    builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();


// ---------- Redis + distributed lock ---------------------------------------

// NOTE: Redis is connected and registered here, but no code in this service uses it yet.
var redisConn = builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException("ConnectionStrings:Redis is missing.");

var redisOptions = ConfigurationOptions.Parse(redisConn);
redisOptions.AbortOnConnectFail = false;   // don't crash at boot
redisOptions.ConnectRetry = 5;
redisOptions.ConnectTimeout = 5000;
redisOptions.SyncTimeout = 5000;

var redis = await ConnectionMultiplexer.ConnectAsync(redisOptions);

builder.Services.AddSingleton<IConnectionMultiplexer>(redis);


// ---------- CQRS ------------------------------------------------------------
// Every use case is a MediatR request and handler pair found automatically in this assembly, so adding a
// feature does not require editing Program.cs.
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);
// Behaviors wrap every command and query. Logging is registered first so it also times validation and the
// handler.
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehaviour<,>));
// Validation runs before any handler, so invalid requests never reach business logic.
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));

// ---------- MassTransit + Outbox -------------------------------------------
builder.Services.AddMassTransit(x =>
{
    x.AddEntityFrameworkOutbox<ReportDbContext>(o =>
    {
        o.UseSqlServer();
        o.UseBusOutbox();
        o.QueryDelay = TimeSpan.FromSeconds(5);
    });

    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(new Uri(builder.Configuration["RabbitMq:Host"]!), h =>
        {
            h.Username(builder.Configuration["RabbitMq:Username"]!);
            h.Password(builder.Configuration["RabbitMq:Password"]!);
        });
        cfg.ConfigureEndpoints(ctx);
    });
});

// ---------- Auth ------------------------------------------------------------
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
    ?? throw new InvalidOperationException("Jwt section missing.");

// Refuse to start with a missing or short signing key; a weak key lets attackers forge tokens.
if (string.IsNullOrWhiteSpace(jwt.SigningKey) || jwt.SigningKey.Length < 32)
    throw new InvalidOperationException("Jwt:SigningKey must be at least 32 characters.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        // A token is accepted only if it was issued by Identity for this audience, is signed with our key and
        // has not expired. Only 30 seconds of clock skew are tolerated.
        // Keep JWT claim names exactly as issued ('sub', 'role') instead of remapping 'sub' to NameIdentifier;
        // controllers read User.FindFirstValue("sub"), which was null before and caused 500 errors.
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "sub",
            RoleClaimType = System.Security.Claims.ClaimTypes.Role
        };
    });
builder.Services.AddAuthorization();

// ---------- Web -------------------------------------------------------------
builder.Services.AddControllers();
// Readiness checks let monitoring tell when the service is running but cannot reach what it needs.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ReportDbContext>("report-db")
    .AddRabbitMQ();

// ---------- Build -----------------------------------------------------------
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MediCare API v1");
        options.RoutePrefix = "swagger";
    });
    Console.WriteLine("Swagger UI: http://localhost:7106/swagger");
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ReportDbContext>();
    // Create or upgrade the schema at startup. Convenient for development; in production run migrations as a
    // deployment step.
    // This service ships without EF migrations. Use them when they exist; otherwise create the schema from the
    // model so the service works on a fresh database without running 'dotnet ef migrations add' first.
    // NOTE: if you later add migrations, drop this service's database once so history starts clean.
    if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync();
    else await db.Database.EnsureCreatedAsync();
}

// Turn unhandled exceptions into HTTP error responses in one place. This needs an exception handler to be
// registered to produce useful responses.
app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    var correlationId = context.Response.Headers["X-Correlation-Id"].ToString();
    app.Logger.LogError(exception, "Unhandled exception. CorrelationId {CorrelationId}", correlationId);
    var name = exception?.GetType().Name ?? string.Empty;
    context.Response.ContentType = "application/json";
    context.Response.StatusCode = name switch
    {
        "ValidationException" => StatusCodes.Status400BadRequest,
        "UnauthorizedException" => StatusCodes.Status401Unauthorized,
        "ForbiddenException" => StatusCodes.Status403Forbidden,
        "KeyNotFoundException" => StatusCodes.Status404NotFound,
        "NotFoundException" => StatusCodes.Status404NotFound,   // MediCare.Common exceptions previously became 500s
        "DomainException" => StatusCodes.Status409Conflict,
        "ConflictException" => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError
    };
    var message = context.Response.StatusCode == StatusCodes.Status500InternalServerError
        ? "An unexpected server error occurred. Check the service logs using the trace ID."
        : exception?.Message ?? "Request failed.";
    await context.Response.WriteAsJsonAsync(new
    {
        error = new { message },
        traceId = string.IsNullOrWhiteSpace(correlationId) ? context.TraceIdentifier : correlationId
    });
}));
// Give every request a correlation ID so it can be traced across services.
app.UseCorrelationId();
app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
// Liveness: the process is running (no dependency checks, so a dependency outage does not get the service
// restarted).
app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
// Readiness: includes the dependency checks registered above.
app.MapHealthChecks("/health/ready");
app.Run();

// ---------- Local config record --------------------------------------------
/// <summary>
/// Typed view of the Jwt configuration section. These values must match what Identity.Api uses to sign
/// tokens, otherwise this service rejects every token.
/// </summary>
public sealed record JwtOptions
{
    public string Issuer { get; init; } = "medicare.identity";
    public string Audience { get; init; } = "medicare.clients";
    public string SigningKey { get; init; } = default!;
    public int AccessTokenMinutes { get; init; } = 15;
    public int RefreshTokenDays { get; init; } = 7;
}
