namespace ConfigCenterExtension.Core;

public class ConfigCenterOptions
{
    public string DefaultProvider { get; set; } = ConfigProviderKind.Consul;

    public ConsulOptions Consul { get; set; } = new();
}
