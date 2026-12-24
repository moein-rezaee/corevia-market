using Logging.Abstractions;
using Logging.Core.Correlation;
using Logging.Core.File;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Logging;

public static class DependencyInjection
{
    public static WebApplicationBuilder AddLoggingExtension(this WebApplicationBuilder builder)
    {
        Configure(builder.Logging, builder.Services, builder.Environment);
        return builder;
    }

    public static IHostApplicationBuilder AddLoggingExtension(this IHostApplicationBuilder builder)
    {
        Configure(builder.Logging, builder.Services, builder.Environment);
        return builder;
    }

    private static void Configure(
        ILoggingBuilder logging,
        IServiceCollection services,
        IHostEnvironment environment)
    {
        logging.ClearProviders();
        logging.AddSimpleConsole(options =>
        {
            options.IncludeScopes = true;
        });

        // Windows Services have no visible console — without a file provider,
        // every log line from a service host is unrecoverable.
        var logDirectory = Environment.GetEnvironmentVariable("COREVIA_LOG_DIR");
        if (!string.IsNullOrWhiteSpace(logDirectory))
        {
            logging.AddProvider(new CoreviaFileLoggerProvider(logDirectory));
        }

        logging.SetMinimumLevel(LogLevel.Information);

        if (environment.IsProduction())
        {
            logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
            logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
            logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);
            logging.AddFilter("Ocelot", LogLevel.Warning);
        }

        services.AddHttpContextAccessor();
        services.AddSingleton<ICorrelationIdAccessor, CorrelationIdAccessor>();
        services.AddSingleton<CorrelationIdMiddleware>();
    }

    public static IApplicationBuilder UseLoggingExtension(this IApplicationBuilder app)
    {
        return app.UseMiddleware<CorrelationIdMiddleware>();
    }
}
