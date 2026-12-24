using BusinessIdExtension.Abstractions;
using BusinessIdExtension.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessIdExtension;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessIdExtension(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IBusinessIdFactory, BusinessIdFactory>();
        return services;
    }
}

