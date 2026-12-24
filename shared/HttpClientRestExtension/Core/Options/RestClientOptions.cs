namespace HttpClientRestExtension.Core.Options;

public class RestClientOptions
{
    public string DefaultProvider { get; set; } = RestClientProviderNames.Default;

    /// <summary>
    /// Additional headers that should be applied to every outgoing request of the default client.
    /// Consumers can override per call.
    /// </summary>
    public IDictionary<string, string> DefaultHeaders { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Optional base URL used for the default HTTP client provider.
    /// </summary>
    public string? DefaultBaseUrl { get; set; }

    /// <summary>
    /// Timeout (seconds) applied to the underlying HttpClient.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Number of retries for transient failures (5xx/408/429 or network errors).
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// Base delay (milliseconds) between retries. Actual delay grows linearly with attempt number.
    /// </summary>
    public int RetryBaseDelayMilliseconds { get; set; } = 200;
}
