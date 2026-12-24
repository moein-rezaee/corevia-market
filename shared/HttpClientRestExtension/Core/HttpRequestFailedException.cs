using System.Net;

namespace HttpClientRestExtension.Core;

public sealed class HttpRequestFailedException : HttpRequestException
{
    public HttpStatusCode StatusCodeValue { get; }
    public string ResponseBody { get; }

    public HttpRequestFailedException(HttpStatusCode statusCode, string responseBody)
        : base($"HTTP request failed with status code {(int)statusCode}", null, statusCode)
    {
        StatusCodeValue = statusCode;
        ResponseBody = responseBody ?? string.Empty;
        // Preserve a short snippet in Data for logging scenarios without overexposing payload
        var snippet = string.IsNullOrWhiteSpace(responseBody) ? string.Empty : (responseBody.Length <= 256 ? responseBody : responseBody.Substring(0, 256));
        this.Data["BodySnippet"] = snippet;
    }
}

