using DidarSyncService.Application.Options;
using DidarSyncService.Application.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DidarSyncService.Infrastructure.Didar;

public static class DependencyInjection
{
    public static IServiceCollection AddDidarProvider(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DidarApiOptions>()
            .Bind(configuration.GetSection(DidarApiOptions.SectionName))
            .PostConfigure(options =>
            {
                options.BaseUrl = FirstNonEmpty(configuration["DIDAR_API_BASE_URL"], options.BaseUrl);
                options.ApiKey = FirstNonEmpty(configuration["DIDAR_API_KEY"], options.ApiKey);
                options.ApiKeyQueryName = FirstNonEmpty(configuration["DIDAR_API_KEY_QUERY_NAME"], options.ApiKeyQueryName);
            })
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<DidarApiOptions>, DidarApiOptionsValidator>();

        services.AddHttpClient("DidarApi", (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<DidarApiOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(options.BaseUrl))
            {
                client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            }

            client.Timeout = TimeSpan.FromSeconds(Math.Max(options.TimeoutSeconds, 1));
        });

        services.AddScoped<IDidarProductGateway, DidarProductGateway>();
        services.AddScoped<IDidarOrderSource, DidarOrderSource>();

        return services;
    }

    private static string FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return string.Empty;
    }
}
