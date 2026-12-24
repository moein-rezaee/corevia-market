namespace ConfigCenterExtension.Core;

public class ConsulOptions
{
    public string Address { get; set; } = string.Empty;

    public string Token { get; set; } = string.Empty;

    public string KeyPrefix { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 10;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Address);
}
