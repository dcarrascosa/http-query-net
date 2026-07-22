namespace HttpQueryDemo.Contracts;

/// <summary>
/// The paged result of a <see cref="ProductQuery"/>.
/// </summary>
/// <param name="Items">Products on the current page.</param>
/// <param name="TotalCount">Total matches across all pages (before paging).</param>
/// <param name="Page">1-based page number that was returned.</param>
/// <param name="PageSize">Effective page size after server-side clamping.</param>
public sealed record ProductQueryResult(
    IReadOnlyList<Product> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    /// <summary>Total number of pages available for this query.</summary>
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    /// <summary>True when a further page exists after the current one.</summary>
    public bool HasNextPage => Page < TotalPages;
}
