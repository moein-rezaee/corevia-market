namespace DidarSyncService.Domain.Ports;

public sealed record SepidarOrderDispatchResult(
    string SepidarOrderId,
    string? SepidarInvoiceId,
    string SepidarCustomerId,
    bool CustomerCreated,
    string RequestPayload,
    string ResponsePayload);

public sealed class SepidarOrderDispatchMappingException : Exception
{
    public SepidarOrderDispatchMappingException(string message, string code)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed class SepidarOrderDispatchFailedException(
    string message,
    int statusCode,
    string requestPayload,
    string responsePayload,
    Exception innerException) : Exception(message, innerException)
{
    public int StatusCode { get; } = statusCode;
    public string RequestPayload { get; } = requestPayload;
    public string ResponsePayload { get; } = responsePayload;
}
