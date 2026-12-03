using PulsoPC.Web.Components;
using PulsoPC.Web;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.MapPost("/api/telemetry/{token}", (string token, PulsoTelemetry telemetry) =>
{
    if (!PulsoTelemetryStore.IsValidToken(token))
        return Results.BadRequest(new { error = "Código de conexión no válido." });

    if (telemetry.Drives.Count > 32 || telemetry.TopProcesses.Count > 20)
        return Results.BadRequest(new { error = "La lectura contiene demasiados elementos." });

    PulsoTelemetryStore.Update(token, telemetry);
    return Results.Ok(new { received = true });
});

app.MapGet("/api/telemetry/{token}", (string token) =>
{
    if (!PulsoTelemetryStore.IsValidToken(token))
        return Results.BadRequest(new { error = "Código de conexión no válido." });

    var telemetry = PulsoTelemetryStore.Get(token);
    return telemetry is null ? Results.NoContent() : Results.Ok(telemetry);
});

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
