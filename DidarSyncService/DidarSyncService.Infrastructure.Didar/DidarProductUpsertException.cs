using System.Net;

namespace DidarSyncService.Infrastructure.Didar;

public sealed class DidarProductUpsertException(
    HttpStatusCode statusCode,
    string? requestPayload,
    string? responsePayload,
    string message) : HttpRequestException(message, null, statusCode)
{
    public string? RequestPayload { get; } = requestPayload;
    public string? ResponsePayload { get; } = responsePayload;
}
