using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

var jsonOutput = new JsonSerializerOptions
{
    WriteIndented = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
};
var options = SmokeOptions.FromEnvironment();
var samplesDirectory = Path.GetFullPath(
    Environment.GetEnvironmentVariable("DIDAR_SMOKE_SAMPLES_DIR")
    ?? Path.Combine(AppContext.BaseDirectory, "../../../../docs/specs/integration-samples"));

Directory.CreateDirectory(samplesDirectory);

if (!options.IsConfigured)
{
    Console.Error.WriteLine("DIDAR_API_BASE_URL and DIDAR_API_KEY are required. Keep the API key in env, not in repo.");
    await WriteSummaryAsync([
        SmokeResult.Failed("preflight", true, "DIDAR_API_BASE_URL and DIDAR_API_KEY are required.")
    ]);
    return 2;
}

using var httpClient = new HttpClient
{
    BaseAddress = options.BaseUrl,
    Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds)
};

var results = new List<SmokeResult>();
results.Add(await RunSearchAsync(
    "product-search",
    options.ProductSearchEndpoint,
    BuildSearchPayload(options, new Dictionary<string, object?>
    {
        ["Code"] = options.ProductCode,
        ["SKU"] = options.ProductCode,
        ["ProductCode"] = options.ProductCode
    }),
    required: true));

results.Add(await RunSearchAsync(
    "deal-search",
    options.DealSearchEndpoint,
    BuildSearchPayload(options, new Dictionary<string, object?>()),
    required: true));

if (!string.IsNullOrWhiteSpace(options.DealId))
{
    var endpoint = options.DealGetEndpoint.Replace("{id}", Uri.EscapeDataString(options.DealId.Trim()), StringComparison.OrdinalIgnoreCase);
    results.Add(await RunGetAsync("deal-get", endpoint, required: true));
}
else
{
    results.Add(SmokeResult.Skipped("deal-get", "DIDAR_SMOKE_DEAL_ID was not set."));
}

if (options.EnableWriteSmoke)
{
    var productPayload = new Dictionary<string, object?>
    {
        ["Id"] = string.IsNullOrWhiteSpace(options.WriteDidarProductId) ? null : options.WriteDidarProductId.Trim(),
        ["Code"] = options.WriteProductCode,
        ["Title"] = "Corevia smoke product",
        ["Unit"] = "عدد",
        ["UnitPrice"] = 1000,
        ["Description"] = "Created by DidarSyncService sandbox smoke verification.",
        ["IsActive"] = true
    };

    if (!string.IsNullOrWhiteSpace(options.ProductCategoryId))
    {
        productPayload["ProductCategoryId"] = options.ProductCategoryId.Trim();
    }

    var writePayload = new Dictionary<string, object?>
    {
        ["Product"] = productPayload
    };

    results.Add(await RunPostAsync("product-save", options.ProductSaveEndpoint, writePayload, required: true));
}
else
{
    results.Add(SmokeResult.Skipped("product-save", "DIDAR_SMOKE_ENABLE_WRITE was not true."));
}

var summaryPath = await WriteSummaryAsync(results);

Console.WriteLine($"Didar smoke summary: {summaryPath}");

return results.Any(r => r.Required && !r.Success) ? 1 : 0;

async Task<SmokeResult> RunSearchAsync(string name, string endpoint, object payload, bool required)
{
    return await RunPostAsync(name, endpoint, payload, required);
}

async Task<SmokeResult> RunPostAsync(string name, string endpoint, object payload, bool required)
{
    var requestPath = AppendApiKey(endpoint, options);
    var started = Stopwatch.StartNew();
    await File.WriteAllTextAsync(
        Path.Combine(samplesDirectory, $"{name}.request.sanitized.json"),
        SanitizeText(JsonSerializer.Serialize(payload, jsonOutput)));

    try
    {
        using var response = await httpClient.PostAsJsonAsync(requestPath, payload, jsonOutput);
        var body = await response.Content.ReadAsStringAsync();
        started.Stop();

        await WriteSanitizedResponseAsync(name, body);

        return new SmokeResult(
            name,
            required,
            response.IsSuccessStatusCode,
            (int)response.StatusCode,
            SanitizeText(response.ReasonPhrase),
            started.ElapsedMilliseconds,
            StripQuery(requestPath),
            null);
    }
    catch (Exception ex)
    {
        started.Stop();
        await WriteSanitizedResponseAsync(name, JsonSerializer.Serialize(new
        {
            Error = ex.GetType().Name,
            ex.Message
        }, jsonOutput));

        return SmokeResult.Failed(name, required, SanitizeText(ex.Message) ?? ex.GetType().Name, started.ElapsedMilliseconds, StripQuery(requestPath));
    }
}

async Task<SmokeResult> RunGetAsync(string name, string endpoint, bool required)
{
    var requestPath = AppendApiKey(endpoint, options);
    var started = Stopwatch.StartNew();
    try
    {
        using var response = await httpClient.GetAsync(requestPath);
        var body = await response.Content.ReadAsStringAsync();
        started.Stop();

        await WriteSanitizedResponseAsync(name, body);

        return new SmokeResult(
            name,
            required,
            response.IsSuccessStatusCode,
            (int)response.StatusCode,
            SanitizeText(response.ReasonPhrase),
            started.ElapsedMilliseconds,
            StripQuery(requestPath),
            null);
    }
    catch (Exception ex)
    {
        started.Stop();
        await WriteSanitizedResponseAsync(name, JsonSerializer.Serialize(new
        {
            Error = ex.GetType().Name,
            ex.Message
        }, jsonOutput));

        return SmokeResult.Failed(name, required, SanitizeText(ex.Message) ?? ex.GetType().Name, started.ElapsedMilliseconds, StripQuery(requestPath));
    }
}

async Task WriteSanitizedResponseAsync(string name, string body)
{
    var path = Path.Combine(samplesDirectory, $"{name}.response.sanitized.json");
    if (string.IsNullOrWhiteSpace(body))
    {
        await File.WriteAllTextAsync(path, "{}");
        return;
    }

    try
    {
        var node = JsonNode.Parse(body);
        Redact(node);
        await File.WriteAllTextAsync(path, node?.ToJsonString(jsonOutput) ?? "{}");
    }
    catch (JsonException)
    {
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(new { Raw = SanitizeText(body) }, jsonOutput));
    }
}

async Task<string> WriteSummaryAsync(IReadOnlyCollection<SmokeResult> smokeResults)
{
    var path = Path.Combine(samplesDirectory, "didar-smoke-summary.sanitized.json");
    await File.WriteAllTextAsync(path, SanitizeText(JsonSerializer.Serialize(new
    {
        GeneratedAtUtc = DateTimeOffset.UtcNow,
        BaseUrl = options.BaseUrlConfigured ? options.BaseUrl.ToString() : null,
        Options = new
        {
            ProductSearchEndpoint = StripQuery(options.ProductSearchEndpoint),
            ProductSaveEndpoint = StripQuery(options.ProductSaveEndpoint),
            DealSearchEndpoint = StripQuery(options.DealSearchEndpoint),
            DealGetEndpoint = StripQuery(options.DealGetEndpoint),
            options.SearchFromField,
            options.SearchLimitField,
            options.SearchCriteriaField,
            options.Limit,
            options.EnableWriteSmoke
        },
        Results = smokeResults
    }, jsonOutput)));

    return path;
}

static Dictionary<string, object?> BuildSearchPayload(SmokeOptions options, object criteria)
{
    return new Dictionary<string, object?>
    {
        [options.SearchFromField] = 0,
        [options.SearchLimitField] = options.Limit,
        [options.SearchCriteriaField] = criteria
    };
}

static string AppendApiKey(string endpoint, SmokeOptions options)
{
    var trimmed = endpoint.TrimStart('/');
    var separator = trimmed.Contains('?', StringComparison.Ordinal) ? "&" : "?";
    return $"{trimmed}{separator}{Uri.EscapeDataString(options.ApiKeyQueryName)}={Uri.EscapeDataString(options.ApiKey)}";
}

static string StripQuery(string path)
{
    var index = path.IndexOf('?', StringComparison.Ordinal);
    return index < 0 ? path : path[..index];
}

void Redact(JsonNode? node)
{
    if (node is JsonObject obj)
    {
        foreach (var property in obj.ToList())
        {
            if (IsSecretKey(property.Key))
            {
                obj[property.Key] = "***REDACTED***";
            }
            else
            {
                Redact(property.Value);
            }
        }
    }
    else if (node is JsonArray array)
    {
        foreach (var child in array)
        {
            Redact(child);
        }
    }
    else if (node is JsonValue value && value.TryGetValue<string>(out var stringValue))
    {
        value.ReplaceWith(SanitizeText(stringValue));
    }
}

static bool IsSecretKey(string key)
{
    return key.Contains("apikey", StringComparison.OrdinalIgnoreCase)
        || key.Contains("apiKey", StringComparison.OrdinalIgnoreCase)
        || key.Contains("authorization", StringComparison.OrdinalIgnoreCase)
        || key.Contains("token", StringComparison.OrdinalIgnoreCase)
        || key.Contains("secret", StringComparison.OrdinalIgnoreCase)
        || key.Contains("password", StringComparison.OrdinalIgnoreCase);
}

string? SanitizeText(string? value)
{
    if (string.IsNullOrEmpty(value))
    {
        return value;
    }

    var sanitized = value;
    if (!string.IsNullOrWhiteSpace(options.ApiKey))
    {
        sanitized = sanitized.Replace(options.ApiKey, "***REDACTED***", StringComparison.Ordinal);
    }

    var queryName = Regex.Escape(options.ApiKeyQueryName);
    return Regex.Replace(
        sanitized,
        $"([?&]{queryName}=)[^&\\s\\\"']+",
        "$1***REDACTED***",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}

internal sealed record SmokeOptions(
    Uri BaseUrl,
    string ApiKey,
    string ApiKeyQueryName,
    string ProductSearchEndpoint,
    string ProductSaveEndpoint,
    string DealSearchEndpoint,
    string DealGetEndpoint,
    string SearchFromField,
    string SearchLimitField,
    string SearchCriteriaField,
    string ProductCode,
    string WriteProductCode,
    string? WriteDidarProductId,
    string? ProductCategoryId,
    string? DealId,
    int Limit,
    int TimeoutSeconds,
    bool EnableWriteSmoke,
    bool BaseUrlConfigured)
{
    public bool IsConfigured => BaseUrlConfigured && BaseUrl.IsAbsoluteUri && !string.IsNullOrWhiteSpace(ApiKey);

    public static SmokeOptions FromEnvironment()
    {
        var baseUrl = EnvReader.String("DIDAR_API_BASE_URL");
        return new SmokeOptions(
            Uri.TryCreate(baseUrl, UriKind.Absolute, out var parsedBaseUrl) ? parsedBaseUrl : new Uri("http://localhost/"),
            EnvReader.String("DIDAR_API_KEY"),
            EnvReader.String("DIDAR_API_KEY_QUERY_NAME", "apikey"),
            EnvReader.String("DIDAR_PRODUCT_SEARCH_ENDPOINT", "api/product/search"),
            EnvReader.String("DIDAR_PRODUCT_SAVE_ENDPOINT", "api/product/save"),
            EnvReader.String("DIDAR_DEAL_SEARCH_ENDPOINT", "api/deal/search"),
            EnvReader.String("DIDAR_DEAL_GET_ENDPOINT", "api/deal/get/{id}"),
            EnvReader.String("DIDAR_SEARCH_FROM_FIELD", "From"),
            EnvReader.String("DIDAR_SEARCH_LIMIT_FIELD", "Limit"),
            EnvReader.String("DIDAR_SEARCH_CRITERIA_FIELD", "Criteria"),
            EnvReader.String("DIDAR_SMOKE_PRODUCT_CODE", "COREVIA-SMOKE-READONLY"),
            EnvReader.String("DIDAR_SMOKE_WRITE_PRODUCT_CODE", $"COREVIA-SMOKE-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}"),
            EnvReader.NullableString("DIDAR_SMOKE_WRITE_DIDAR_PRODUCT_ID"),
            EnvReader.NullableString("DIDAR_SMOKE_PRODUCT_CATEGORY_ID") ?? EnvReader.NullableString("DIDAR_DEFAULT_PRODUCT_CATEGORY_ID"),
            EnvReader.NullableString("DIDAR_SMOKE_DEAL_ID"),
            EnvReader.Int("DIDAR_SMOKE_LIMIT", 2),
            EnvReader.Int("DIDAR_SMOKE_TIMEOUT_SECONDS", 60),
            EnvReader.Bool("DIDAR_SMOKE_ENABLE_WRITE"),
            !string.IsNullOrWhiteSpace(baseUrl));
    }
}

internal sealed record SmokeResult(
    string Name,
    bool Required,
    bool Success,
    int? StatusCode,
    string? Reason,
    long? ElapsedMs,
    string? Endpoint,
    string? SkipReason)
{
    public static SmokeResult Skipped(string name, string reason)
    {
        return new SmokeResult(name, false, true, null, null, null, null, reason);
    }

    public static SmokeResult Failed(string name, bool required, string reason, long? elapsedMs = null, string? endpoint = null)
    {
        return new SmokeResult(name, required, false, null, reason, elapsedMs, endpoint, null);
    }
}

internal static class EnvReader
{
    public static string String(string name, string fallback = "")
    {
        return Environment.GetEnvironmentVariable(name) ?? fallback;
    }

    public static string? NullableString(string name)
    {
        return Environment.GetEnvironmentVariable(name);
    }

    public static int Int(string name, int fallback)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(name), out var value) ? value : fallback;
    }

    public static bool Bool(string name)
    {
        return bool.TryParse(Environment.GetEnvironmentVariable(name), out var value) && value;
    }
}
