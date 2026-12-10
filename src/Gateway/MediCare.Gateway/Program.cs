// API gateway: the single entry point the web UI talks to. It only routes and applies cross-cutting rules
// (CORS); it contains no business logic, so services can move or scale without the UI knowing.
var builder = WebApplication.CreateBuilder(args);

//// Add services to the container.

//builder.Services.AddControllers();
//// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
//builder.Services.AddOpenApi();

// YARP reads its routes and destination clusters from the ReverseProxy config section, so adding or moving a
// service is a configuration change, not a code change.
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// ---------- CORS: the gateway is the single browser-facing entry point ------
// Individual services do NOT define CORS; adding it there as well would make the
// browser receive duplicate Access-Control-Allow-Origin headers and reject them.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? new[] { "http://localhost:5000" };
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(allowedOrigins)
     .AllowAnyHeader()
     .AllowAnyMethod()
     // Without this the browser hides the header from JavaScript, so the web UI could never show the
     // "Reference ID" used to find a request in the logs.
     .WithExposedHeaders("X-Correlation-Id")
     .AllowCredentials()));   // SignalR requires credentials, so origins must be explicit

builder.Services.AddHttpClient();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();   // must run before the proxy endpoint

// ---------- Correlation ID ----------------------------------------------------------------------------
// Every request gets one ID that follows it through the gateway and every service (header X-Correlation-Id).
// The browser sends its own; when a caller (Swagger, curl) sends none, the gateway creates it here so the
// request can still be traced. The gateway writes one log line per request carrying that ID, which is the
// first place to look when a request "disappears" before reaching a service.
app.Use(async (context, next) =>
{
    var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Gateway");
    var id = context.Request.Headers["X-Correlation-Id"].FirstOrDefault();
    if (string.IsNullOrWhiteSpace(id) || id.Length > 64) id = Guid.NewGuid().ToString("N");
    context.Request.Headers["X-Correlation-Id"] = id;                 // forwarded to the service by the proxy
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Correlation-Id"] = id;
        return Task.CompletedTask;
    });

    var started = System.Diagnostics.Stopwatch.StartNew();
    using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id }))
    {
        await next();
        logger.LogInformation("{Method} {Path} -> {Status} in {Elapsed} ms [CorrelationId {CorrelationId}]",
            context.Request.Method, context.Request.Path, context.Response.StatusCode, started.ElapsedMilliseconds, id);
    }
});

// ---------- System status -----------------------------------------------------------------------------
// GET /api/system/status asks every configured service for /health/live and /health/ready, so "is the service
// running?" and "can it reach its database?" are answered in one place (the Admin > System status page).
app.MapGet("/api/system/status", async (IHttpClientFactory factory, IConfiguration config, CancellationToken ct) =>
{
    var http = factory.CreateClient();
    http.Timeout = TimeSpan.FromSeconds(3);

    async Task<(int Status, long Ms, string? Error)> Probe(string baseAddress, string path)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            using var response = await http.GetAsync(new Uri(new Uri(baseAddress), path), ct);
            return ((int)response.StatusCode, sw.ElapsedMilliseconds, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return (0, sw.ElapsedMilliseconds, ex is TaskCanceledException ? "timeout" : "not reachable");
        }
    }

    var checks = config.GetSection("ReverseProxy:Clusters").GetChildren().Select(async cluster =>
    {
        var address = cluster.GetSection("Destinations:d1:Address").Value ?? "";
        var live = await Probe(address, "health/live");
        var ready = live.Status == 0 ? live : await Probe(address, "health/ready");
        return new ServiceStatus(cluster.Key, address, live.Status is > 0 and < 500, ready.Status == 200, live.Status, ready.Status, live.Ms, live.Error);
    });
    return Results.Ok(await Task.WhenAll(checks));
});

// Forward /api/* and /hubs/* requests to the service that owns them (including SignalR WebSocket traffic).
app.MapReverseProxy();

//app.UseHttpsRedirection();

//app.UseAuthorization();

//app.MapControllers();

app.Run();

/// <summary>One row of the system status page.</summary>
public sealed record ServiceStatus(
    string Service, string Address, bool Up, bool Ready, int LiveStatus, int ReadyStatus, long Ms, string? Error);
