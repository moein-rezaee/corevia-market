using System.Text.Json;

namespace DidarSyncService.Infrastructure.Didar;

internal sealed class DidarApiSearchEnvelope(JsonDocument document, JsonElement response, JsonElement list, int? totalCount) : IDisposable
{
    private readonly JsonDocument _document = document;

    public JsonElement Response { get; } = response;
    public JsonElement List { get; } = list;
    public int? TotalCount { get; } = totalCount;

    public void Dispose()
    {
        _document.Dispose();
    }
}

internal sealed class DidarApiSingleEnvelope : IDisposable
{
    private readonly JsonDocument _document;

    public DidarApiSingleEnvelope(JsonDocument document, JsonElement value)
    {
        _document = document;
        Value = value;
    }

    public JsonElement Value { get; }

    public void Dispose()
    {
        _document.Dispose();
    }
}

internal static class DidarApiEnvelopeParser
{
    public static DidarApiSearchEnvelope ParseSearch(string json)
    {
        var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
        var root = document.RootElement;
        var response = ResolveResponse(root);
        var list = ResolveList(response);
        var totalCount = TryGetInt32(response, "TotalCount")
            ?? TryGetInt32(response, "totalCount")
            ?? TryGetInt32(root, "TotalCount")
            ?? TryGetInt32(root, "totalCount");

        return new DidarApiSearchEnvelope(document, response, list, totalCount);
    }

    public static DidarApiSingleEnvelope ParseSingle(string json)
    {
        var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
        return new DidarApiSingleEnvelope(document, ResolveSingle(ResolveResponse(document.RootElement)));
    }

    public static JsonElement ResolveResponse(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Object)
        {
            if (root.TryGetProperty("Response", out var response))
            {
                return response;
            }

            if (root.TryGetProperty("response", out var lowerResponse))
            {
                return lowerResponse;
            }
        }

        return root;
    }

    private static JsonElement ResolveList(JsonElement response)
    {
        if (response.ValueKind == JsonValueKind.Array)
        {
            return response;
        }

        if (response.ValueKind != JsonValueKind.Object)
        {
            return default;
        }

        if (response.TryGetProperty("List", out var list) || response.TryGetProperty("list", out list))
        {
            return list;
        }

        if (response.TryGetProperty("Items", out var items) || response.TryGetProperty("items", out items))
        {
            return items;
        }

        return default;
    }

    private static JsonElement ResolveSingle(JsonElement response)
    {
        if (response.ValueKind == JsonValueKind.Array)
        {
            return response.EnumerateArray().FirstOrDefault();
        }

        if (response.ValueKind != JsonValueKind.Object)
        {
            return response;
        }

        if (response.TryGetProperty("List", out var list) || response.TryGetProperty("list", out list))
        {
            return list.ValueKind == JsonValueKind.Array ? list.EnumerateArray().FirstOrDefault() : list;
        }

        if (response.TryGetProperty("Item", out var item) || response.TryGetProperty("item", out item))
        {
            return item;
        }

        if (response.TryGetProperty("Product", out var product) || response.TryGetProperty("product", out product))
        {
            return product;
        }

        if (response.TryGetProperty("Deal", out var deal) || response.TryGetProperty("deal", out deal))
        {
            return deal;
        }

        return response;
    }

    private static int? TryGetInt32(JsonElement element, string propertyName)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out var number))
        {
            return number;
        }

        return property.ValueKind == JsonValueKind.String && int.TryParse(property.GetString(), out var parsed)
            ? parsed
            : null;
    }
}
