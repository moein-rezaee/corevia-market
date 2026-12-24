using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProviderPolicyExtension.Abstractions;
using ProviderPolicyExtension.Core;

namespace ProviderPolicyExtension;

public static class DependencyInjection
{
    public static IServiceCollection AddProviderPolicyExtension(this IServiceCollection services, IConfiguration _)
    {
        services.AddSingleton<IProviderPolicy, ProviderPolicyService>();
        return services;
    }
}
