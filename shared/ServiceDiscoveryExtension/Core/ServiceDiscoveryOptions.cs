namespace ServiceDiscoveryExtension.Core;

public sealed class ServiceDiscoveryOptions
{
    public string DefaultProvider { get; set; } = ServiceDiscoveryProviderKind.Consul;

    public ConsulDiscoveryOptions Consul { get; set; } = new();
}

public sealed class ConsulDiscoveryOptions
{
    public bool Enabled { get; set; } = true;

    public string Address { get; set; } = "http://127.0.0.1:8500";

    public string? Token { get; set; }

    public bool RequirePassing { get; set; } = true;

    public int TimeoutSeconds { get; set; } = 5;

    public List<string> BlockedNodeNames { get; set; } = new();

    public bool RequireNonBlockedNode { get; set; } = false;
}
