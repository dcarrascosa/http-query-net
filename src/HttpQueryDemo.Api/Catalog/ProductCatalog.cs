using HttpQueryDemo.Contracts;

namespace HttpQueryDemo.Api.Catalog;

/// <summary>
/// A tiny in-memory product catalogue. Stands in for whatever real data store
/// you'd query in production (SQL, a search index, etc.). All the interesting
/// filtering happens in <see cref="Query"/>, driven entirely by the
/// <see cref="ProductQuery"/> that arrived in the request body.
/// </summary>
public sealed class ProductCatalog
{
    // Guard rail: never let a caller ask for an unbounded page.
    private const int MaxPageSize = 100;

    private readonly IReadOnlyList<Product> _products = Seed();

    /// <summary>
    /// Applies a <see cref="ProductQuery"/> and returns a paged result.
    /// Pure and side-effect free — running it twice with the same query yields
    /// the same answer, which is exactly what QUERY's idempotency promises.
    /// </summary>
    public ProductQueryResult Query(ProductQuery query)
    {
        IEnumerable<Product> matches = _products;

        if (!query.IncludeInactive)
            matches = matches.Where(p => p.IsActive);

        if (query.InStockOnly)
            matches = matches.Where(p => p.InStock > 0);

        if (query.Ids is { Count: > 0 } ids)
        {
            var idSet = ids.ToHashSet();
            matches = matches.Where(p => idSet.Contains(p.Id));
        }

        if (query.Categories is { Count: > 0 } categories)
        {
            var categorySet = categories.ToHashSet(StringComparer.OrdinalIgnoreCase);
            matches = matches.Where(p => categorySet.Contains(p.Category));
        }

        if (query.Tags is { Count: > 0 } tags)
        {
            var tagSet = tags.ToHashSet(StringComparer.OrdinalIgnoreCase);
            matches = matches.Where(p => p.Tags.Any(tagSet.Contains));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            matches = matches.Where(p =>
                p.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (query.MinPrice is { } min)
            matches = matches.Where(p => p.Price >= min);

        if (query.MaxPrice is { } max)
            matches = matches.Where(p => p.Price <= max);

        matches = Sort(matches, query.SortBy, query.Descending);

        // Materialise once so we can both count and page without re-enumerating.
        var filtered = matches.ToList();
        var totalCount = filtered.Count;

        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
        var page = Math.Max(query.Page, 1);
        var items = filtered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new ProductQueryResult(items, totalCount, page, pageSize);
    }

    private static IEnumerable<Product> Sort(
        IEnumerable<Product> source, ProductSortField sortBy, bool descending) =>
        (sortBy, descending) switch
        {
            (ProductSortField.Price, false) => source.OrderBy(p => p.Price),
            (ProductSortField.Price, true) => source.OrderByDescending(p => p.Price),
            (ProductSortField.InStock, false) => source.OrderBy(p => p.InStock),
            (ProductSortField.InStock, true) => source.OrderByDescending(p => p.InStock),
            (ProductSortField.Name, true) => source.OrderByDescending(p => p.Name),
            _ => source.OrderBy(p => p.Name),
        };

    private static IReadOnlyList<Product> Seed() =>
    [
        new(1001, "Aurora Mechanical Keyboard", "keyboards", 129.90m, 42, true, ["mechanical", "rgb", "wireless"]),
        new(1002, "Nimbus Low-Profile Keyboard", "keyboards", 99.00m, 0, true, ["low-profile", "wireless"]),
        new(1003, "Pulse Gaming Mouse", "mice", 59.90m, 130, true, ["gaming", "rgb", "wireless"]),
        new(1004, "Drift Ergonomic Mouse", "mice", 45.00m, 8, true, ["ergonomic", "wired"]),
        new(1005, "Vertex 27\" 4K Monitor", "monitors", 349.00m, 15, true, ["4k", "ips", "usb-c"]),
        new(1006, "Vertex 34\" Ultrawide", "monitors", 599.00m, 5, true, ["ultrawide", "curved", "usb-c"]),
        new(1007, "Echo USB Microphone", "audio", 89.00m, 60, true, ["usb", "podcast"]),
        new(1008, "Echo XLR Microphone", "audio", 159.00m, 0, false, ["xlr", "studio"]),
        new(1009, "Halo 1080p Webcam", "video", 69.00m, 24, true, ["1080p", "usb"]),
        new(1010, "Halo 4K Webcam", "video", 149.00m, 12, true, ["4k", "usb", "hdr"]),
        new(1011, "Cobalt USB-C Hub", "accessories", 39.90m, 200, true, ["usb-c", "hub"]),
        new(1012, "Cobalt Laptop Stand", "accessories", 29.90m, 75, true, ["aluminium", "stand"]),
        new(1013, "Retro Model-M Keyboard", "keyboards", 189.00m, 3, false, ["buckling-spring", "vintage"]),
        new(1014, "Photon Wireless Charger", "accessories", 24.90m, 0, true, ["qi", "wireless"]),
        new(1015, "Photon Desk Mat XL", "accessories", 19.90m, 140, true, ["desk-mat"]),
    ];
}
