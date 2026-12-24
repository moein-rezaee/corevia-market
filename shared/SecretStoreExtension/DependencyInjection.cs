using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SecretStoreExtension.Abstractions;
using SecretStoreExtension.Core;
using SecretStoreExtension.Vault;

namespace SecretStoreExtension;

public static class DependencyInjection
{
    public static IServiceCollection AddSecretStoreExtension(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SecretStoreOptions>(configuration.GetSection("SecretStore"));

        services.PostConfigure<SecretStoreOptions>(options =>
        {
            var mountPath = configuration["SecretStore:MountPath"];
            if (!string.IsNullOrWhiteSpace(mountPath))
            {
                options.Vault.Mount = mountPath;
            }

            var envMount = configuration["VAULT_MOUNT"];
            if (!string.IsNullOrWhiteSpace(envMount))
            {
                options.Vault.Mount = envMount;
            }

            var addr = configuration["VAULT_ADDR"];
            if (!string.IsNullOrWhiteSpace(addr))
            {
                options.Vault.Address = addr;
            }

            var token = configuration["VAULT_TOKEN"];
            if (!string.IsNullOrWhiteSpace(token))
            {
                options.Vault.Token = token;
            }
        });

        services.AddHttpClient("SecretStore.Vault", (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<SecretStoreOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(options.Vault.Address))
            {
                client.BaseAddress = new Uri(options.Vault.Address);
            }

            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, options.Vault.TimeoutSeconds));
        });

        services.AddSingleton<ISecretProvider>(sp =>
        {
            var client = sp.GetRequiredService<IHttpClientFactory>().CreateClient("SecretStore.Vault");
            var options = sp.GetRequiredService<IOptions<SecretStoreOptions>>();
            return new VaultSecretProvider(client, options);
        });

        services.AddSingleton<ISecretProviderFactory, SecretProviderFactory>();
        services.AddSingleton<ISecretStoreService, SecretStoreService>();

        return services;
    }

    public static IServiceCollection AddSecretStoreExtensionWithValidation(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSecretStoreExtension(configuration);

        var vaultAddress = configuration["VAULT_ADDR"] ?? configuration["SecretStore:Vault:Address"];
        if (string.IsNullOrWhiteSpace(vaultAddress))
        {
            throw new InvalidOperationException(
                "Vault address is not configured. Set VAULT_ADDR or SecretStore:Vault:Address.");
        }

        return services;
    }
}
