using System.Text.Json.Nodes;
using SepidarExtension.Services;

namespace SepidarExtension.Interfaces;

public interface ISepidarClient
{
    Task<JsonObject?> RegisterAsync(SepidarClientOptions options, CancellationToken ct = default);
    Task<JsonObject?> LoginAsync(SepidarClientOptions options, JsonObject registerNode, CancellationToken ct = default);
}

