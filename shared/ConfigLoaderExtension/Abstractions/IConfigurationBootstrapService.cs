using Microsoft.Extensions.Configuration;

namespace ConfigLoaderExtension.Abstractions;

public interface IConfigurationBootstrapService
{
    IDictionary<string, string?> LoadMergedConfiguration(IConfiguration configuration);
}
