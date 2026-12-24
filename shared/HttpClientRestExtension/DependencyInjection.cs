using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Core;
using HttpClientRestExtension.Core.Contracts;
using HttpClientRestExtension.Core.Options;
using HttpClientRestExtension.Providers.Default;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace HttpClientRestExtension;

public static class DependencyInjection
{
    public static IServiceCollection AddHttpClientRestExtension(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);

        ArgumentNullException.ThrowIfNull(configuration);

        // Prevent duplicate registration
        if (services.Any(s => s.ServiceType == typeof(IHttpRestClientFactory)))
        {
            return services;
        }

        services.Configure<RestClientOptions>(configuration.GetSection("HttpClientRest"));

        services.AddSingleton<IRequestUriBuilder>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<RestClientOptions>>().Value;
            var baseUrl = options.DefaultBaseUrl;
            return new DefaultRequestUriBuilder(string.IsNullOrWhiteSpace(baseUrl) ? null : new Uri(baseUrl));
        });

        services.AddSingleton<IJsonSerializerAdapter, SystemTextJsonSerializerAdapter>();
        services.AddSingleton<IHttpContentFactory, JsonContentFactory>();
        services.AddSingleton<IHttpResponseReader, DefaultHttpResponseReader>();
        services.AddSingleton<IHeadersApplier>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<RestClientOptions>>().Value;
            return new DefaultHeadersApplier(new Dictionary<string, string>(options.DefaultHeaders, StringComparer.OrdinalIgnoreCase));
        });

        services.AddHttpClient(RestClientProviderNames.Default, (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<RestClientOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(options.DefaultBaseUrl)
                && Uri.TryCreate(options.DefaultBaseUrl, UriKind.Absolute, out var uri))
            {
                client.BaseAddress = uri;
            }
            var timeoutSeconds = Math.Max(options.TimeoutSeconds, 1);
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        });

        services.AddSingleton<IHttpRestClientProvider, DefaultHttpRestClientProvider>();
        services.AddSingleton<IHttpRestClientFactory, HttpRestClientFactory>();
        services.AddScoped<IHttpRestClient>(sp => sp.GetRequiredService<IHttpRestClientFactory>().GetDefault());

        return services;
    }
}
