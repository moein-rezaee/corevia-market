namespace ServiceDiscoveryExtension.Core;

public sealed class ServiceEndpoint
{
    public string ServiceName { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public int Port { get; set; }

    public string? ServiceId { get; set; }

    public string Status { get; set; } = string.Empty;

    public IReadOnlyCollection<string> Tags { get; set; } = Array.Empty<string>();

    public string? NodeName { get; set; }
}
