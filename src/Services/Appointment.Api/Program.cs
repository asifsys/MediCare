using System.Text;
using Appointment.Api.Features.Shared;
using Appointment.Api.Infrastructure;
using Appointment.Api.Infrastructure.Clients;
using Appointment.Api.Infrastructure.Consumers;
using Appointment.Api.Infrastructure.Repositories;
using FluentValidation;
using MassTransit;
using MediCare.Common.Time;
using MediCare.Observability;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RedLockNet;
using RedLockNet.SERedis;
using RedLockNet.SERedis.Configuration;
using Serilog;
using Serilog.Formatting.Compact;
using StackExchange.Redis;
using MediCare.Resilience;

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
    .Enrich.WithProperty("Service", "Appointment.Api")
    .WriteTo.Console(new CompactJsonFormatter())
    .WriteTo.Seq(ctx.Configuration["Seq:Url"] ?? "http://localhost:5341"));

// ---------- Database --------------------------------------------------------
// Fail at startup when the connection string is missing instead of failing on the first request.

var conn = builder.Configuration.GetConnectionString("AppointmentDb")
    ?? throw new InvalidOperationException( "ConnectionStrings:AppointmentDb is missing.");

builder.Services.AddDbContext<AppointmentDbContext>(options =>
{
    options.UseSqlServer(conn, sql =>
    {
        // Retry transient SQL Server errors.
        sql.EnableRetryOnFailure( 5, TimeSpan.FromSeconds(10), null);

        // Keep Appointment API migration history separate.
        sql.MigrationsHistoryTable("__EFMigrationsHistory", "appointment");
    });
});


// ---------- Redis + distributed lock ---------------------------------------

// Redis backs the distributed lock that stops two people booking the same slot at once, even when several
// instances of this service are running.
var redisConn = builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException("ConnectionStrings:Redis is missing.");

var redisOptions = ConfigurationOptions.Parse(redisConn);
redisOptions.AbortOnConnectFail = false; // keep the API process alive during a Redis outage
redisOptions.ConnectRetry = 5;
redisOptions.ConnectTimeout = 5000;
redisOptions.SyncTimeout = 5000;
redisOptions.KeepAlive = 60;
redisOptions.ReconnectRetryPolicy = new ExponentialRetry(5000);

// AbortOnConnectFail=false allows the multiplexer to reconnect in the background. It does NOT
// start Redis. Booking requests return 503 while IsConnected is false; readiness also reports Redis.
var redis = await ConnectionMultiplexer.ConnectAsync(redisOptions);
redis.ConnectionFailed += (_, e) =>
    Log.Warning(e.Exception, "Appointment.Api Redis connection failed: {FailureType}", e.FailureType);
redis.ConnectionRestored += (_, e) =>
    Log.Information("Appointment.Api Redis connection restored: {FailureType}", e.FailureType);

builder.Services.AddSingleton<IConnectionMultiplexer>(redis);
builder.Services.AddSingleton<IDistributedLockFactory>(_ =>
    RedLockFactory.Create(new List<RedLockMultiplexer> { new(redis) }));

// ---------- Cross-cutting ---------------------------------------------------
builder.Services.AddSingleton<IClock, SystemClock>();

// ---------- Repositories + services ----------------------------------------
builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
// Reads use a separate Dapper-based repository from writes (EF Core). This is CQRS: fast, flexible queries
// without loading whole aggregates.
builder.Services.AddScoped<IAppointmentReadRepository, AppointmentReadRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
// Booking has its own service because it must hold a lock around several steps.
builder.Services.AddScoped<IAppointmentBookingService, AppointmentBookingService>();

// ---------- HTTP client to Doctor.Api --------------------------------------
// Typed client for Doctor.Api with a short timeout so a slow doctor service cannot hang the caller. It is
// registered but not called by any use case yet.
builder.Services.AddHttpClient<IDoctorClient, DoctorClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Services:DoctorApi"]!);
    c.Timeout = TimeSpan.FromSeconds(10);
});

// ---------- CQRS ------------------------------------------------------------
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);
// Behaviors wrap every command and query. Logging is registered first so it also times validation and the
// handler.
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehaviour<,>));
// Validation runs before any handler, so invalid requests never reach business logic.
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));

// ---------- Resilience --------------------------------------------
builder.Services.AddMediCareResilience(builder.Configuration);
// ---------- MassTransit + Outbox -------------------------------------------
builder.Services.AddMassTransit(x =>
{
    // Listen for payment results from the Payment service so an appointment can be confirmed automatically
    // once it is paid.
    x.AddConsumer<PaymentSucceededConsumer>();

    // Transactional outbox: messages are saved in the same database transaction as the business data and sent
    // afterwards, so a message is never lost and never sent for data that was rolled back.
    x.AddEntityFrameworkOutbox<AppointmentDbContext>(o =>
    {
        o.UseSqlServer();
        o.UseBusOutbox();
        o.QueryDelay = TimeSpan.FromSeconds(5);
    });

    x.UsingRabbitMq((ctx, cfg) =>
    {
        var host = builder.Configuration["RabbitMq:Host"]!;
        cfg.Host(new Uri(host), h =>
        {
            h.Username(builder.Configuration["RabbitMq:Username"]!);
            h.Password(builder.Configuration["RabbitMq:Password"]!);
        });
        // Create RabbitMQ queues automatically for every registered consumer.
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
// Readiness checks the database, Redis and RabbitMQ so monitoring can tell when the service is up but unable
// to do real work.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppointmentDbContext>("appointment-db")
    .AddRedis(redisConn, "redis")
    .AddRabbitMQ();

// Register Notification API HTTP client
builder.Services.AddHttpClient<INotifyClient, NotifyClient>(client =>
{
    var notificationApiUrl =
        builder.Configuration["Services:NotificationApi:BaseUrl"];

    if (string.IsNullOrWhiteSpace(notificationApiUrl))
    {
        throw new InvalidOperationException(
            "Notification API BaseUrl is not configured.");
    }

    client.BaseAddress = new Uri(notificationApiUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MediCare API v1");
        options.RoutePrefix = "swagger";
    });
    Console.WriteLine("Swagger UI: http://localhost:7104/swagger");
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppointmentDbContext>();
    // Create or upgrade the schema at startup. Convenient for development; in production run migrations as a
    // deployment step.
    await db.Database.MigrateAsync();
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
        "RedisLockUnavailableException" => StatusCodes.Status503ServiceUnavailable,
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
// Liveness: the process is running (no dependency checks, so a Redis outage does not get the service
// restarted).
app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
// Readiness: includes the dependency checks registered above.
app.MapHealthChecks("/health/ready");
app.Run();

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
