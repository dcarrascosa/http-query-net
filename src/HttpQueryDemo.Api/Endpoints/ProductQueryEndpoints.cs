using HttpQueryDemo.Api.Catalog;
using HttpQueryDemo.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace HttpQueryDemo.Api.Endpoints;

/// <summary>
/// Maps the product-search endpoint using the HTTP <c>QUERY</c> method.
/// </summary>
public static class ProductQueryEndpoints
{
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
            (ProductCatalog catalog, [FromBody] ProductQuery query) =>
            {
                var result = catalog.Query(query);
                return Results.Ok(result);
            })
            .WithName("QueryProducts")
            .WithSummary("Search the product catalogue with a rich query body (HTTP QUERY).");

        return app;
    }
}
