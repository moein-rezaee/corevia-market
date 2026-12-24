namespace SecretStoreExtension.Core;

public class SecretStoreOptions
{
    public string DefaultProvider { get; set; } = SecretProviderKind.Vault;

    public VaultOptions Vault { get; set; } = new();
}
