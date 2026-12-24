namespace SecretStoreExtension.Core;

public class VaultOptions
{
    public string Address { get; set; } = string.Empty;

    public string Mount { get; set; } = "kv";

    public string Token { get; set; } = string.Empty;

    public string TokenEnvVar { get; set; } = "VAULT_TOKEN";

    public string Namespace { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 10;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Address);
}
