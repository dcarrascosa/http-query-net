using System.Text.Json;
using HttpQueryDemo.Client;
using HttpQueryDemo.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Root configuration at the binary's folder so appsettings.json is found
// regardless of the shell's current directory.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

// Aspire service defaults: OpenTelemetry plus — crucially for us — service
// discovery and a standard resilience handler applied to *every* HttpClient.
// That's why there's no explicit .AddStandardResilienceHandler() below.
builder.AddServiceDefaults();

// The API is addressed by its logical service name. Service discovery resolves
// "catalog-api" from Aspire (when orchestrated) or from the "Services" section
// of appsettings.json (when this console is run on its own).
var baseUrl = builder.Configuration["CatalogApi:BaseUrl"] ?? "http://catalog-api";

// Register the typed client through IHttpClientFactory. Retries are safe here
// because QUERY is idempotent — a guarantee POST can't give you.
builder.Services.AddHttpClient<CatalogClient>(client =>
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"));

using var host = builder.Build();
var catalog = host.Services.GetRequiredService<CatalogClient>();

Console.WriteLine($"HTTP QUERY client → {baseUrl}\n");

var scenarios = new (string Title, ProductQuery Query)[]
{
    ("Bulk id lookup — three products by id",
        new ProductQuery { Ids = [1005, 1006, 1010] }),

    ("Faceted search — keyboards & mice in stock, dearest first",
        new ProductQuery
        {
            Categories = ["keyboards", "mice"],
            InStockOnly = true,
            SortBy = ProductSortField.Price,
            Descending = true,
        }),

    ("Tag + price filter — anything USB-C under €50",
        new ProductQuery { Tags = ["usb-c"], MaxPrice = 50m }),

    ("Include inactive — every 'Echo' product, even unpublished",
        new ProductQuery { Search = "echo", IncludeInactive = true }),
};

try
{
    foreach (var (title, query) in scenarios)
    {
        await RunScenarioAsync(catalog, title, query);
    }
}
catch (HttpRequestException ex)
{
    Console.Error.WriteLine($"\nCould not reach the API at {baseUrl}.");
    Console.Error.WriteLine("Is it running? Try: dotnet run --project src/HttpQueryDemo.Api");
    Console.Error.WriteLine($"({ex.Message})");
    return 1;
}

return 0;

static async Task RunScenarioAsync(CatalogClient catalog, string title, ProductQuery query)
{
    Console.WriteLine($"── {title} ".PadRight(64, '─'));
    Console.WriteLine("QUERY body: " + JsonSerializer.Serialize(query, ProductJson.Options));

    var result = await catalog.QueryAsync(query);

    Console.WriteLine($"→ {result.TotalCount} match(es), page {result.Page}/{result.TotalPages}:");
    foreach (var p in result.Items)
    {
        var flags = p.IsActive ? "" : " [inactive]";
        Console.WriteLine($"   • {p.Name,-32} {p.Price,8:0.00} €  ({p.InStock} in stock){flags}");
    }

    Console.WriteLine();
}
