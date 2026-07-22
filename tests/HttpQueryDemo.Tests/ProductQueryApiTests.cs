using System.Net;
using System.Net.Http.Json;
using System.Text;
using HttpQueryDemo.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HttpQueryDemo.Tests;

/// <summary>
/// Drives the real API in-memory through WebApplicationFactory and exercises
/// the HTTP QUERY endpoint end to end — including the guarantees that make
/// QUERY the right verb: it reads via a body, and it's idempotent.
/// </summary>
public sealed class ProductQueryApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private HttpClient Client => factory.CreateClient();

    private static Task<HttpResponseMessage> SendQueryAsync(HttpClient client, ProductQuery query) =>
        client.SendAsync(new HttpRequestMessage(HttpMethod.Query, "/products/query")
        {
            Content = JsonContent.Create(query, options: ProductJson.Options),
        });

    [Fact]
    public async Task Query_filters_by_category()
    {
        var response = await SendQueryAsync(Client, new ProductQuery { Categories = ["monitors"] });

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<ProductQueryResult>(ProductJson.Options);

        Assert.NotNull(result);
        Assert.NotEmpty(result.Items);
        Assert.All(result.Items, p => Assert.Equal("monitors", p.Category));
    }

    [Fact]
    public async Task Query_is_idempotent()
    {
        var query = new ProductQuery { Tags = ["usb-c"], SortBy = ProductSortField.Price };

        // Compare the raw response bodies: idempotency is a wire-level promise,
        // so the exact same bytes must come back for the exact same request.
        var first = await (await SendQueryAsync(Client, query)).Content.ReadAsStringAsync();
        var second = await (await SendQueryAsync(Client, query)).Content.ReadAsStringAsync();

        Assert.Equal(first, second);
    }

    [Fact]
    public async Task Query_bulk_lookup_returns_only_requested_ids()
    {
        var response = await SendQueryAsync(Client, new ProductQuery { Ids = [1005, 1006, 9999] });

        var result = await response.Content.ReadFromJsonAsync<ProductQueryResult>(ProductJson.Options);

        Assert.NotNull(result);
        Assert.Equal([1005, 1006], result.Items.Select(p => p.Id).OrderBy(id => id));
    }

    [Fact]
    public async Task Query_hides_inactive_products_by_default()
    {
        var withoutInactive = await (await SendQueryAsync(Client,
            new ProductQuery { Search = "echo" })).Content
            .ReadFromJsonAsync<ProductQueryResult>(ProductJson.Options);
        var withInactive = await (await SendQueryAsync(Client,
            new ProductQuery { Search = "echo", IncludeInactive = true })).Content
            .ReadFromJsonAsync<ProductQueryResult>(ProductJson.Options);

        Assert.NotNull(withoutInactive);
        Assert.NotNull(withInactive);
        Assert.All(withoutInactive.Items, p => Assert.True(p.IsActive));
        Assert.Contains(withInactive.Items, p => !p.IsActive);
        Assert.True(withInactive.TotalCount > withoutInactive.TotalCount);
    }

    [Fact]
    public async Task Query_clamps_page_size_to_the_server_maximum()
    {
        // Ask for an absurd page size; the server must not honour it blindly.
        var result = await (await SendQueryAsync(Client,
            new ProductQuery { PageSize = 10_000 })).Content
            .ReadFromJsonAsync<ProductQueryResult>(ProductJson.Options);

        Assert.NotNull(result);
        Assert.True(result.PageSize <= 100);
    }

    [Fact]
    public async Task Get_on_the_query_endpoint_is_not_allowed()
    {
        // The route only speaks QUERY — a GET must be rejected with 405.
        var response = await Client.GetAsync("/products/query");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Fact]
    public async Task Query_response_advertises_cacheability()
    {
        var response = await SendQueryAsync(Client, new ProductQuery { Categories = ["mice"] });

        // QUERY is cacheable — the endpoint says so, and hands URL-keyed caches
        // a Content-Location they can actually use as a key (RFC 10008).
        Assert.True(response.Headers.CacheControl?.Public);
        Assert.Equal(TimeSpan.FromSeconds(60), response.Headers.CacheControl?.MaxAge);
        Assert.StartsWith("/products/query-results/",
            response.Content.Headers.ContentLocation?.ToString());
    }

    [Fact]
    public async Task Content_location_resolves_to_the_same_result_via_get()
    {
        var queryResponse = await SendQueryAsync(Client,
            new ProductQuery { Categories = ["monitors"], SortBy = ProductSortField.Price });
        var location = queryResponse.Content.Headers.ContentLocation!.ToString();

        var getResponse = await Client.GetAsync(location);

        // The advertised resource is an ordinary GET — and returns exactly the
        // bytes the QUERY did. That's what makes the result cacheable anywhere.
        getResponse.EnsureSuccessStatusCode();
        Assert.Equal(
            await queryResponse.Content.ReadAsStringAsync(),
            await getResponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Unknown_query_result_token_returns_not_found()
    {
        var response = await Client.GetAsync("/products/query-results/not-something-we-minted");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Malformed_body_returns_bad_request()
    {
        var response = await Client.SendAsync(new HttpRequestMessage(HttpMethod.Query, "/products/query")
        {
            Content = new StringContent("{ this is not json", Encoding.UTF8, "application/json"),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
