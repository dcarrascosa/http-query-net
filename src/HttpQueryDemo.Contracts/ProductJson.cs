using System.Text.Json;
using System.Text.Json.Serialization;

namespace HttpQueryDemo.Contracts;

/// <summary>
/// Shared JSON settings so the client, the API and the tests all serialise
/// <see cref="ProductQuery"/> / <see cref="ProductQueryResult"/> the same way.
/// </summary>
public static class ProductJson
{
    /// <summary>
    /// Web defaults (camelCase, case-insensitive) plus string enums, so a query
    /// can say <c>"sortBy": "price"</c> instead of the opaque integer <c>1</c>.
    /// </summary>
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        // Keep the QUERY body as small as the query itself: omit unset filters.
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
