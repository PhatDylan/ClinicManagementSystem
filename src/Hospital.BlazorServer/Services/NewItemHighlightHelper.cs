using System.Text.Json;

namespace Hospital.BlazorServer.Services;

public static class NewItemHighlightHelper
{
    public static int? ExtractCreatedId(JsonElement response)
    {
        if (response.ValueKind != JsonValueKind.Object)
            return null;

        if (response.TryGetProperty("id", out var idProp) && idProp.TryGetInt32(out var id))
            return id;

        if (response.TryGetProperty("data", out var dataProp) &&
            dataProp.ValueKind == JsonValueKind.Object &&
            dataProp.TryGetProperty("id", out var nestedId) &&
            nestedId.TryGetInt32(out var id2))
        {
            return id2;
        }

        return null;
    }

    public static IEnumerable<T> PinNewFirst<T>(
        IEnumerable<T> items,
        Func<T, int> idSelector,
        int? newlyCreatedId)
    {
        if (!newlyCreatedId.HasValue)
            return items;

        return items.OrderByDescending(x => idSelector(x) == newlyCreatedId.Value);
    }
}
