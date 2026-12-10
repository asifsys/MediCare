using System.Text;
using Serilog;
using Serilog.Formatting.Compact;
using System.Text.Json.Serialization;
using Examination.Api.Infrastructure;
using Examination.Api.Infrastructure.Clients;
using MediCare.Observability;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

// =====================================================================================================
// Examination.Api  -  port 7109
// Doctor examination -> QA review -> payment -> final report, plus the monthly doctor report (Excel).
// Same conventions as the other MediCare services: JWT from Identity.Api, own database, correlation IDs,
// /health/live and /health/ready.
// =====================================================================================================
var builder = WebApplication.CreateBuilder(args);
// Structured JSON logs go to the console and to Seq. The 'Service' property tells services apart once the logs of
// all of them are collected together; CorrelationId (added by UseCorrelationId) ties one request across services.
builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "Examination.Api")
    .WriteTo.Console(new CompactJsonFormatter())
    .WriteTo.Seq(ctx.Configuration["Seq:Url"] ?? "http://localhost:5341"));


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

// ---------- Database (its own database: MediCare_Examination) --------------------------------------
var conn = builder.Configuration.GetConnectionString("ExaminationDb")
    ?? throw new InvalidOperationException("ConnectionStrings:ExaminationDb is missing.");
builder.Services.AddDbContext<ExaminationDbContext>(o =>
    o.UseSqlServer(conn, sql => sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null)));

// ---------- Calls to other services ----------------------------------------------------------------
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<CorrelationIdDelegatingHandler>();
builder.Services.AddTransient<BearerForwardingHandler>();

builder.Services.AddHttpClient<IAppointmentClient, AppointmentClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Services:AppointmentApi"] ?? "http://localhost:7104/");
    c.Timeout = TimeSpan.FromSeconds(10);
})
.AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
.AddHttpMessageHandler<BearerForwardingHandler>();

// Notifications are created by a direct call to Notification.Api (best effort).
builder.Services.AddHttpClient<INotifyClient, NotifyClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Services:NotificationApi"] ?? "http://localhost:7107/");
    c.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddHttpClient<IPatientClient, PatientClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Services:PatientApi"] ?? "http://localhost:7102/");
    c.Timeout = TimeSpan.FromSeconds(10);
})
.AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
.AddHttpMessageHandler<BearerForwardingHandler>();

// ---------- Authentication (tokens are issued by Identity.Api) -------------------------------------
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
    ?? throw new InvalidOperationException("Jwt section missing.");
if (string.IsNullOrWhiteSpace(jwt.SigningKey) || jwt.SigningKey.Length < 32)
    throw new InvalidOperationException("Jwt:SigningKey must be at least 32 characters.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        // Keep claim names exactly as issued ('sub', 'role') so User.FindFirstValue("sub") works.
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

// Enums travel as text ("Finalized") so the web UI can compare by name.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddHealthChecks().AddDbContextCheck<ExaminationDbContext>("examination-db");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MediCare Examination API v1");
        options.RoutePrefix = "swagger";
    });
}

// Create the database and tables on first start. This service ships without EF migrations, so the schema is
// created from the model; if migrations are added later, they are used instead (drop the database once first).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ExaminationDbContext>();
    if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync();
    else await db.Database.EnsureCreatedAsync();
}

// One place that turns exceptions into HTTP answers. Business-rule problems are the caller's to fix (4xx),
// not "server errors".
app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    var correlationId = context.Response.Headers["X-Correlation-Id"].ToString();
    var name = exception?.GetType().Name ?? string.Empty;
    var status = name switch
    {
        "ExaminationValidationException" => StatusCodes.Status400BadRequest,
        "WorkflowException" => StatusCodes.Status409Conflict,
        "DbUpdateConcurrencyException" => StatusCodes.Status409Conflict,
        "UpstreamException" => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status500InternalServerError
    };
    if (status == StatusCodes.Status500InternalServerError)
        app.Logger.LogError(exception, "Unhandled exception. CorrelationId {CorrelationId}", correlationId);
    else
        app.Logger.LogInformation("{Type}: {Message}", name, exception?.Message);

    context.Response.ContentType = "application/json";
    context.Response.StatusCode = status;
    var message = status switch
    {
        StatusCodes.Status500InternalServerError => "An unexpected server error occurred. Check the service logs using the trace ID.",
        StatusCodes.Status409Conflict when name == "DbUpdateConcurrencyException" => "Someone else changed this examination at the same time. Reload and try again.",
        _ => exception?.Message ?? "Request failed."
    };
    await context.Response.WriteAsJsonAsync(new
    {
        error = new { message },
        traceId = string.IsNullOrWhiteSpace(correlationId) ? context.TraceIdentifier : correlationId
    });
}));

app.UseCorrelationId();
app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready");
app.Run();

/// <summary>Typed view of the Jwt section; must match what Identity.Api signs with.</summary>
public sealed record JwtOptions
{
    public string Issuer { get; init; } = "medicare.identity";
    public string Audience { get; init; } = "medicare.clients";
    public string SigningKey { get; init; } = default!;
    public int AccessTokenMinutes { get; init; } = 15;
    public int RefreshTokenDays { get; init; } = 7;
}
