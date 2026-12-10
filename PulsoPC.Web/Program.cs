using System.Security.Cryptography;
using System.Text;
using PulsoPC.Web.Components;
using PulsoPC.Web.Models;
using PulsoPC.Web.Services;

var builder = WebApplication.CreateBuilder(args);
var port = Environment.GetEnvironmentVariable("PORT") ?? "10000";

builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSingleton<PcMetricsStore>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

// El agente local envía una lectura cada 2 segundos.
// Configurar PULSOPC_AGENT_KEY como variable de entorno en Render.
app.MapPost("/api/metrics", (HttpRequest request, PcMetrics metrics,
    IConfiguration configuration, PcMetricsStore store) =>
{
    var expectedKey = configuration["PULSOPC_AGENT_KEY"];
    var suppliedKey = request.Headers["X-Agent-Key"].ToString();

    if (string.IsNullOrWhiteSpace(expectedKey))
        return Results.Problem("Falta configurar PULSOPC_AGENT_KEY en el servidor.", statusCode: 503);

    var expected = Encoding.UTF8.GetBytes(expectedKey);
    var supplied = Encoding.UTF8.GetBytes(suppliedKey);
    if (expected.Length != supplied.Length ||
        !CryptographicOperations.FixedTimeEquals(expected, supplied))
        return Results.Unauthorized();

    if (string.IsNullOrWhiteSpace(metrics.DeviceId) ||
        string.IsNullOrWhiteSpace(metrics.DeviceName))
        return Results.BadRequest("Falta la identificación del computador.");

    metrics.CapturedAt = DateTimeOffset.UtcNow;
    store.Update(metrics);
    return Results.Ok(new { received = true, metrics.DeviceId, metrics.CapturedAt });
});

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", service = "PulsoPC" }));

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
