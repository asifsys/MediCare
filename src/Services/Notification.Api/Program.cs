using System.Text;
using FluentValidation;
using MassTransit;                                // ← critical for UsingRabbitMq + outbox
using MediCare.Common.Time;
using MediCare.Observability;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Notification.Api.Features.Shared.Behaviours;
using Notification.Api.Hubs;
using Notification.Api.Infrastructure;
using Notification.Api.Infrastructure.Channels;
using Notification.Api.Infrastructure.Consumers;
using Notification.Api.Infrastructure.Repositories;
using Notification.Api.Options;
using Serilog;
using Serilog.Formatting.Compact;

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
    .Enrich.WithProperty("Service", "Notification.Api")
    .WriteTo.Console(new CompactJsonFormatter())
    .WriteTo.Seq(ctx.Configuration["Seq:Url"] ?? "http://localhost:5341"));

// ---------- Database --------------------------------------------------------
// Fail at startup when the connection string is missing instead of failing on the first request.
var conn = builder.Configuration.GetConnectionString("NotificationDb")
    ?? throw new InvalidOperationException("ConnectionStrings:NotificationDb is missing.");

builder.Services.AddDbContext<NotificationDbContext>(o =>
    // Automatically retry transient SQL errors such as network blips or failovers.
    o.UseSqlServer(conn, sql => sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null)));

// ---------- Cross-cutting ---------------------------------------------------
builder.Services.AddSingleton<IClock, SystemClock>();

// ---------- Repositories + UoW ---------------------------------------------
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationReadRepository, NotificationReadRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// ---------- Channels --------------------------------------------------------
// Each delivery channel implements INotificationChannel. The handler receives all of them, so adding a
// channel (for example push) is one registration.
builder.Services.AddScoped<INotificationChannel, SignalRChannel>();
builder.Services.AddScoped<INotificationChannel, EmailChannel>();
builder.Services.AddScoped<INotificationChannel, NoopSmsChannel>();

// ---------- Options ---------------------------------------------------------
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.Configure<SmsOptions>(builder.Configuration.GetSection("Sms"));

// ---------- SignalR ---------------------------------------------------------
// Real-time push to the browser. Detailed errors are shown only in development so internals are not leaked in
// production.
builder.Services.AddSignalR(o =>
{
    o.EnableDetailedErrors = builder.Environment.IsDevelopment();
    o.MaximumReceiveMessageSize = 64 * 1024;
    o.KeepAliveInterval = TimeSpan.FromSeconds(15);
});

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
    // The consumers listen for events from the other services and turn them into notifications.
    x.AddConsumer<AppointmentBookedConsumer>();
    x.AddConsumer<AppointmentCancelledConsumer>();
    x.AddConsumer<PaymentSucceededConsumer>();
    x.AddConsumer<ReportUploadedConsumer>();

    // Transactional outbox: messages are saved in the same database transaction as the business data and sent
    // afterwards, so a message is never lost and never sent for data that was rolled back.
    x.AddEntityFrameworkOutbox<NotificationDbContext>(o =>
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

        // SignalR: allow token via query string for WebSocket upgrades
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                var accessToken = ctx.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) &&
                    ctx.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    ctx.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

// ---------- Web -------------------------------------------------------------
builder.Services.AddControllers();
// Readiness checks let monitoring tell when the service is running but cannot reach what it needs.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<NotificationDbContext>("notification-db")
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
    Console.WriteLine("Swagger UI: http://localhost:7107/swagger");
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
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
// The SignalR endpoint. The gateway forwards /hubs/notifications to it, including the WebSocket upgrade.
app.MapHub<NotificationsHub>("/hubs/notifications");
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
