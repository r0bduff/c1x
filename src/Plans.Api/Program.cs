var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi(); // serves the OpenAPI document at /openapi/v1.json

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// No UseHttpsRedirection: in production, Cloudflare Tunnel terminates TLS and the
// container serves plain HTTP on 8080. Redirecting here would cause a redirect loop.

// Serves the built Angular app from wwwroot (copied in by the Dockerfile; empty in dev,
// where you use `ng serve` instead).
app.UseStaticFiles();

app.MapControllers();

// Unknown /api/* routes return 404 JSON-style instead of falling through to the SPA.
app.MapFallback("/api/{**rest}", () => Results.NotFound());

// Any other unknown path (e.g. /tote-wall?bays=5) returns index.html so Angular's
// router can handle it. Without this, refreshing a deep link would 404.
app.MapFallbackToFile("index.html");

app.Run();
