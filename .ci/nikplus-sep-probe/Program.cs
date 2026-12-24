using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

try
{
    using var input = await JsonDocument.ParseAsync(Console.OpenStandardInput());
    var root = input.RootElement;
    var baseUrl = root.GetProperty("baseUrl").GetString();
    var tokenPath = root.GetProperty("tokenPath").GetString();
    var payload = root.GetProperty("payload").Deserialize<SepTokenRequest>();

    if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(tokenPath) || payload is null)
    {
        Console.WriteLine("Probe input is incomplete");
        return 2;
    }

    using var client = new HttpClient
    {
        BaseAddress = new Uri(baseUrl, UriKind.Absolute),
        Timeout = TimeSpan.FromSeconds(30)
    };

    var target = new Uri(client.BaseAddress, tokenPath);
    Console.WriteLine($".NET SEP request target host={target.Host} path={target.AbsolutePath}");

    using var response = await client.PostAsJsonAsync(tokenPath, payload);
    Console.WriteLine($".NET SEP HTTP={(int)response.StatusCode} name={response.StatusCode}");

    var responseText = await response.Content.ReadAsStringAsync();
    try
    {
        using var responseJson = JsonDocument.Parse(responseText);
        var json = responseJson.RootElement;
        var status = GetRawValue(json, "status");
        var errorCode = GetRawValue(json, "errorCode");
        var tokenReturned = json.TryGetProperty("token", out var token) &&
            token.ValueKind == JsonValueKind.String &&
            !string.IsNullOrWhiteSpace(token.GetString());

        Console.WriteLine($".NET SEP JSON status={status} error_code={errorCode} token_returned={(tokenReturned ? "yes" : "no")}");
    }
    catch (JsonException)
    {
        Console.WriteLine($".NET SEP response was not JSON; body_bytes={System.Text.Encoding.UTF8.GetByteCount(responseText)}");
    }

    return 0;
}
catch (Exception exception)
{
    Console.WriteLine($".NET SEP probe failed: {exception.GetType().Name}");
    return 1;
}

static string GetRawValue(JsonElement json, string name) =>
    json.TryGetProperty(name, out var value) ? value.GetRawText() : "";

internal sealed class SepTokenRequest
{
    [JsonPropertyName("action")]
    public string Action { get; init; } = "token";

    [JsonPropertyName("TerminalId")]
    public string TerminalId { get; init; } = "";

    [JsonPropertyName("Amount")]
    public long Amount { get; init; }

    [JsonPropertyName("ResNum")]
    public string ResNum { get; init; } = "";

    [JsonPropertyName("RedirectUrl")]
    public string RedirectUrl { get; init; } = "";

    [JsonPropertyName("CellNumber")]
    public string CellNumber { get; init; } = "";
}
