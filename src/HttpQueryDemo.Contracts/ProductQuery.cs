namespace HttpQueryDemo.Contracts;

/// <summary>
/// A rich, read-only product search sent in the <b>body</b> of an HTTP QUERY
/// request. This is the whole point of QUERY: expressing a query too complex
/// (and potentially too large) to fit comfortably in a URL's query string,
/// without lying about intent by using POST.
/// <para>
/// Every property is optional. An empty query means "match everything"
/// (first page). Because QUERY is <i>safe</i> and <i>idempotent</i>, sending the
/// same body twice must always yield the same result and never change state.
/// </para>
/// </summary>
public sealed record ProductQuery
{
    /// <summary>Restrict to these ids (bulk lookup). Empty/null = no id filter.</summary>
    public IReadOnlyList<int>? Ids { get; init; }

    /// <summary>Restrict to these category slugs. Empty/null = any category.</summary>
    public IReadOnlyList<string>? Categories { get; init; }

    /// <summary>Match products having <b>any</b> of these tags. Empty/null = any.</summary>
    public IReadOnlyList<string>? Tags { get; init; }

    /// <summary>Case-insensitive substring match against the product name.</summary>
    public string? Search { get; init; }

    /// <summary>Inclusive minimum price filter.</summary>
    public decimal? MinPrice { get; init; }

    /// <summary>Inclusive maximum price filter.</summary>
    public decimal? MaxPrice { get; init; }

    /// <summary>When true, only products with <c>InStock &gt; 0</c> are returned.</summary>
    public bool InStockOnly { get; init; }

    /// <summary>By default inactive products are hidden; set true to include them.</summary>
    public bool IncludeInactive { get; init; }

    /// <summary>Field to sort by. Defaults to <see cref="ProductSortField.Name"/>.</summary>
    public ProductSortField SortBy { get; init; } = ProductSortField.Name;

    /// <summary>Sort direction. Defaults to ascending.</summary>
    public bool Descending { get; init; }

    /// <summary>1-based page number. Defaults to 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Page size (clamped server-side). Defaults to 20.</summary>
    public int PageSize { get; init; } = 20;
}

/// <summary>Sortable fields for a <see cref="ProductQuery"/>.</summary>
public enum ProductSortField
{
    Name,
    Price,
    InStock
}
