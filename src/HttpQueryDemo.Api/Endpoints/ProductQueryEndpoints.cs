using System.Text.Json;
using HttpQueryDemo.Api.Catalog;
using HttpQueryDemo.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace HttpQueryDemo.Api.Endpoints;

/// <summary>
/// Maps the product-search endpoint using the HTTP <c>QUERY</c> method.
/// </summary>
public static class ProductQueryEndpoints
{
    // QUERY is cacheable, and this demo says so explicitly. 60s is arbitrary
    // but long enough to observe a cache hit while experimenting.
    private const string CacheControlValue = "public, max-age=60";

    public static IEndpointRouteBuilder MapProductQueryEndpoints(this IEndpointRouteBuilder app)
    {
        // The heart of the demo.
        //
        // We use HttpMethods.Query — a first-class constant in ASP.NET Core 10 —
        // instead of the magic string "QUERY". MapMethods lets us register any
        // verb, so this is how you expose QUERY today with minimal APIs.
        //
        // The ProductQuery arrives in the *request body* as JSON. Minimal APIs
        // bind it just like they would for a POST; [FromBody] makes that intent
        // explicit and unambiguous.
        app.MapMethods("/products/query", [HttpMethods.Query],
            (ProductCatalog catalog, [FromBody] ProductQuery query, HttpContext context) =>
            {
                var result = catalog.Query(query);

                // RFC 10008's caching mechanism: a URL-keyed cache can't tell two
                // QUERY requests apart (same URL, different bodies), so the origin
                // advertises a Content-Location — a plain GET-able resource that
                // identifies *this* query's result. Any intermediary can cache it.
                context.Response.Headers.ContentLocation = ResultLocation(query);
                context.Response.Headers.CacheControl = CacheControlValue;

                return Results.Ok(result);
            })
            .WithName("QueryProducts")
            .WithSummary("Search the product catalogue with a rich query body (HTTP QUERY).");

        // The GET twin of the endpoint above: the query is encoded in the URL, so
        // the result is an ordinary, addressable, cacheable resource. In production
        // you'd typically persist a query id or hash instead of encoding the whole
        // query into the path — this keeps the demo stateless.
        app.MapGet("/products/query-results/{encodedQuery}",
            (ProductCatalog catalog, string encodedQuery, HttpContext context) =>
            {
                if (TryDecodeQuery(encodedQuery) is not { } query)
                    return Results.NotFound();

                context.Response.Headers.CacheControl = CacheControlValue;
                return Results.Ok(catalog.Query(query));
            })
            .WithName("GetQueryResult")
            .WithSummary("Fetch a previously advertised QUERY result by its Content-Location.");

        return app;
    }

    /// <summary>Builds the Content-Location path for a query (base64url of its canonical JSON).</summary>
    private static string ResultLocation(ProductQuery query) =>
        "/products/query-results/" + WebEncoders.Base64UrlEncode(
            JsonSerializer.SerializeToUtf8Bytes(query, ProductJson.Options));

    private static ProductQuery? TryDecodeQuery(string encodedQuery)
    {
        try
        {
            var bytes = WebEncoders.Base64UrlDecode(encodedQuery);
            return JsonSerializer.Deserialize<ProductQuery>(bytes, ProductJson.Options);
        }
        catch (Exception e) when (e is FormatException or JsonException)
        {
            // Not something we minted — treat as an unknown resource.
            return null;
        }
    }
}
