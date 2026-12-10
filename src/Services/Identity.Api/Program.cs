using FluentValidation;
using Identity.Api.Infrastructure;
using Identity.Api.Options;
using MediCare.Common.Time;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Serilog;
using Serilog.Formatting.Compact;
using MediCare.Observability;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
// Structured JSON logs go to the console and to Seq. The 'Service' property tells services apart once the logs of
// all of them are collected together; CorrelationId (added by UseCorrelationId) ties one request across services.
builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "Identity.Api")
    .WriteTo.Console(new CompactJsonFormatter())
    .WriteTo.Seq(ctx.Configuration["Seq:Url"] ?? "http://localhost:5341"));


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

builder.Services.AddDbContext<IdentityDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("IdentityDb")));
// Clock is injected rather than read directly so time-dependent rules can be tested with a fixed time.
builder.Services.AddScoped<IClock, SystemClock>();
builder.Services.AddScoped<ITokenService, TokenService>();
// Every use case is a MediatR request and handler pair found automatically in this assembly, so adding a
// feature does not require editing Program.cs.
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));
// Registers the FluentValidation rules. NOTE: this service does not register a MediatR validation behavior,
// so these validators are not executed automatically yet.
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);
builder.Services.AddTransient(typeof(MediatR.IPipelineBehavior<,>), typeof(Identity.Api.Features.ValidationBehaviour<,>));

// JWT setup
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    // Validate issuer, audience, signature and expiry for all protected identity endpoints.
    .AddJwtBearer(o =>
    {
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

builder.Services.AddControllers();
builder.Services.AddHealthChecks().AddDbContextCheck<IdentityDbContext>();
builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(o => !string.IsNullOrWhiteSpace(o.SigningKey),
              "Jwt:SigningKey is required.")
    // HMAC signing needs a long random key. A short key is guessable and would let an attacker forge tokens,
    // so the service refuses to start with one.
    .Validate(o => o.SigningKey?.Length >= 32,
              "Jwt:SigningKey must be at least 32 characters.")
    .ValidateOnStart();


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MediCare API v1");
        options.RoutePrefix = "swagger";
    });
    Console.WriteLine("Swagger UI: http://localhost:7101/swagger");
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    // Apply pending migrations at startup so a fresh environment gets its schema automatically. Convenient
    // for development; in production run migrations as a deployment step.
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db, builder.Configuration, app.Environment.IsDevelopment());
}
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
app.UseCorrelationId();
app.UseSerilogRequestLogging();
//app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/ready");
app.Run();
