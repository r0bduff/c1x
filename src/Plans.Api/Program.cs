using Microsoft.AspNetCore.StaticFiles;
using System.Reflection;
using Microsoft.Extensions.Options;
using Plans.Api.Configuration;
using Plans.Api.Email;
using Plans.Api.Payments;
using Plans.Api.Support;
using Plans.Core.Engine;
using Plans.Data;
using Plans.Data.Reference;

var builder = WebApplication.CreateBuilder(args);

// The build runs this file to write the API description (EP-Model-Viewer/ST-01). There is no
// database then, and nothing is served, so the database steps below are skipped.
var describingApi = Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

// One JSON style (camelCase, lowercase enum strings) for controllers and the OpenAPI document.
builder.Services.AddControllers().AddJsonOptions(options => ApiJson.Configure(options.JsonSerializerOptions));
builder.Services.ConfigureHttpJsonOptions(options => ApiJson.Configure(options.SerializerOptions));
// Serves the OpenAPI document at /openapi/v1.json (Development and UAT only; see below).
builder.Services.AddOpenApi(options => options.AddSchemaTransformer<OpenApiSchemaFixes>().AddDeviceKeyHeader());
builder.Services.AddProblemDetails(); // error bodies are ProblemDetails (RFC 9457)

// Configure is called on every input change, so it is rate limited per visitor (ST-08 Req 4).
builder.Services.AddConfigureRateLimit(builder.Configuration);

// PostgreSQL + the reference-data provider (ST-07). The connection string comes from
// ConnectionStrings:Plans (env ConnectionStrings__Plans); start-up stops with a clear message
// if it's missing.
builder.Services.AddPlansData(describingApi
    ? "Host=no-database.invalid" // never connected to
    : builder.Configuration.GetConnectionString("Plans"));

// The plans, their catalog and the configure pipeline (ST-08).
builder.Services.AddPlans();
builder.Services.AddSingleton<EmailSender>();
builder.Services.AddHostedService(services => services.GetRequiredService<EmailSender>());
builder.Services.AddHttpClient<TurnstileVerifier>(client => client.Timeout = TimeSpan.FromSeconds(5))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

// Stripe (EP-Paid-Plans/ST-02). No request logging: a session id in an address can claim a purchase.
builder.Services.AddHttpClient<StripeApi>(client =>
{
    client.BaseAddress = new Uri(StripeApi.BaseAddress);
    client.Timeout = TimeSpan.FromSeconds(15);
}).RemoveAllLoggers();

// Which build this is (version, commit, built-at), reported by GET /api/v1/health
// (EP-Release-Pipeline/ST-01).
builder.Services.AddSingleton(BuildInfo.FromAssembly(typeof(Program).Assembly));

var app = builder.Build();

// Reject malformed tool files before serving requests or starting the database.
app.Services.GetRequiredService<ToolCatalog>();

if (!describingApi && string.IsNullOrWhiteSpace(app.Configuration[TurnstileVerifier.SecretKeySetting]))
    app.Logger.LogInformation("The support spam check is skipped because TURNSTILE_SECRET_KEY is unset.");

// An unexpected failure (a bug) is a 500 with a ProblemDetails body, never a bare error.
app.UseExceptionHandler();

// Apply pending migrations (creates tables and seed rows on a fresh database) and load the
// reference data, before serving any request (PE-D16).
if (!describingApi)
    app.Services.PreparePlansDatabase();

// Build the plan catalog now: it checks every plan, so a broken plan stops the deploy here
// rather than failing a user's request later (ST-05 Req 4).
app.Services.GetRequiredService<IPlanCatalog>();

// Reading the settings validates them, so a bad one stops start-up here. Not ValidateOnStart: that
// throws inside app.Run, which disposes the host while a test may still be starting it (DF-008).
_ = app.Services.GetRequiredService<IOptions<ConfigureRateLimitOptions>>().Value;

// The API description is for developers, testers and the QA agent: served in Development
// and UAT, never in Production (RP-D18).
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment(AppEnvironments.Uat))
{
    app.MapOpenApi();
}

// No UseHttpsRedirection: in production, Cloudflare Tunnel terminates TLS and the
// container serves plain HTTP on 8080. Redirecting here would cause a redirect loop.

// Serves the built Angular app from wwwroot (copied in by the Dockerfile; empty in dev,
// where you use `ng serve` instead).
app.UseStaticFiles(new StaticFileOptions
{
    // The tools' models (web/public/models): a type it doesn't know isn't served.
    ContentTypeProvider = new FileExtensionContentTypeProvider { Mappings = { [".glb"] = "model/gltf-binary" } },
});

// Only endpoints that opt in are limited.
app.UseRateLimiter();

app.MapControllers();

// Unknown /api/* routes return 404 JSON-style instead of falling through to the SPA. The same
// for /openapi/* where the document isn't served (Production): /openapi/v1.json has a file
// extension so the SPA fallback skips it anyway, but an extensionless /openapi/... would get
// index.html.
app.MapFallback("/api/{**rest}", () => Results.NotFound());
app.MapFallback("/openapi/{**rest}", () => Results.NotFound());

// Any other unknown path (e.g. /tote-wall?bays=5) returns index.html so Angular's
// router can handle it. Without this, refreshing a deep link would 404.
app.MapFallbackToFile("index.html");

app.Run();
