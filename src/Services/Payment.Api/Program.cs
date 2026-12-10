using System.Text;
using FluentValidation;
using MassTransit;
using MediCare.Common.Time;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Payment.Api.Features.Shared.Behaviours;
using Payment.Api.Infrastructure;
using Payment.Api.Infrastructure.Consumers;
using Payment.Api.Infrastructure.Gateways;
using Payment.Api.Infrastructure.Repositories;
using MediCare.Observability;
using Payment.Api.Options;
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

// Structured JSON logs go to the console and to Seq. The 'Service' property tells the services apart once
// logs from all of them are collected together.
builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "Payment.Api")
    .WriteTo.Console(new CompactJsonFormatter())
    .WriteTo.Seq(ctx.Configuration["Seq:Url"] ?? "http://localhost:5341"));

// Fail at startup when the connection string is missing instead of failing on the first request.
var conn = builder.Configuration.GetConnectionString("PaymentDb")
    ?? throw new InvalidOperationException("ConnectionStrings:PaymentDb is missing.");

builder.Services.AddDbContext<PaymentDbContext>(o =>
    // Automatically retry transient SQL errors such as network blips or failovers.
    o.UseSqlServer(conn, sql => sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null)));

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
builder.Services.AddScoped<IInvoiceReadRepository, InvoiceReadRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
// The payment provider is behind an interface so it can be swapped or faked in tests.
builder.Services.AddScoped<IPaymentGateway, StripePaymentGateway>();

builder.Services.Configure<StripeOptions>(builder.Configuration.GetSection("Stripe"));

// Every use case is a MediatR request and handler pair found automatically in this assembly, so adding a
// feature does not require editing Program.cs.
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);
// Behaviors wrap every command and query. Logging is registered first so it also times validation and the
// handler.
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehaviour<,>));
// Validation runs before any handler, so invalid requests never reach business logic.
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));

// Messaging with RabbitMQ: the service listens for booked appointments to raise invoices.
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<AppointmentBookedConsumer>();

    // Transactional outbox: messages are saved in the same database transaction as the business data and sent
    // afterwards, so a message is never lost and never sent for data that was rolled back.
    x.AddEntityFrameworkOutbox<PaymentDbContext>(o =>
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

// NOTE: unlike the other services, this one does not check that the signing key is present and long enough.
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()!;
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
            NameClaimType = "sub",
            RoleClaimType = System.Security.Claims.ClaimTypes.Role
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddControllers();
// Readiness checks let monitoring tell when the service is running but cannot reach what it needs.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<PaymentDbContext>("payment-db")
    .AddRabbitMQ();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MediCare API v1");
        options.RoutePrefix = "swagger";
    });
    Console.WriteLine("Swagger UI: http://localhost:7105/swagger");
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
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
