using System.Text.Json.Serialization;
using HttpQueryDemo.Api.Catalog;
using HttpQueryDemo.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// Aspire service defaults: OpenTelemetry, health checks, service discovery.
builder.AddServiceDefaults();

// The in-memory catalogue is stateless and thread-safe, so a singleton is fine.
builder.Services.AddSingleton<ProductCatalog>();

// Accept string enum values in the query body (e.g. "sortBy": "price").
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

// Serve the interactive playground (wwwroot/index.html) at the site root.
app.UseDefaultFiles();
app.UseStaticFiles();

// Aspire health/liveness endpoints (/health and /alive in development).
app.MapDefaultEndpoints();

// The star of the show: GET-like semantics, POST-like body → HTTP QUERY.
app.MapProductQueryEndpoints();

app.Run();

// Exposed so the integration test project can drive the app in-memory
// via WebApplicationFactory<Program>.
public partial class Program;
