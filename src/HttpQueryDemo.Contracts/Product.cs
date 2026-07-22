namespace HttpQueryDemo.Contracts;

/// <summary>
/// A product in the catalogue. This is the shape returned by a QUERY.
/// </summary>
/// <param name="Id">Stable identifier.</param>
/// <param name="Name">Display name.</param>
/// <param name="Category">Category slug, e.g. "keyboards".</param>
/// <param name="Price">Unit price in EUR.</param>
/// <param name="InStock">Units currently available.</param>
/// <param name="IsActive">Whether the product is published/sellable.</param>
/// <param name="Tags">Free-form tags used for faceted search.</param>
public record Product(
    int Id,
    string Name,
    string Category,
    decimal Price,
    int InStock,
    bool IsActive,
    IReadOnlyList<string> Tags);
