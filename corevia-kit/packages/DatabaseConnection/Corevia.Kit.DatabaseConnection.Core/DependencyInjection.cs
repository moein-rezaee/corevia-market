using Corevia.Kit.DatabaseConnection.Abstractions;
using Corevia.Kit.DatabaseConnection.Providers.Postgres;
using Corevia.Kit.DatabaseConnection.Providers.SqlServer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Corevia.Kit.DatabaseConnection.Core;

/// <summary>
/// The single registration entry point for a Port-2 ("own storage") service's database layer.
/// <c>AddCoreviaDatabase&lt;TContext&gt;</c> reads the configured <see cref="DatabaseProviderKind"/>
/// and internally dispatches to the matching provider's connection-string builder and EF Core
/// <c>UseNpgsql</c>/<c>UseSqlServer</c> registration, so the calling service never branches on
/// engine itself and ends up with a single Infrastructure/Database project instead of one
/// project per engine.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddCoreviaDatabase<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<CoreviaDatabaseOptions>? configureOptions = null)
        where TContext : DbContext
    {
        var options = new CoreviaDatabaseOptions();
        configureOptions?.Invoke(options);

        var (provider, rawValue, source) = DatabaseProviderResolver.Resolve(configuration, options);

        // Logged via Console (not ILogger) because this runs during service registration,
        // before the DI container - and therefore the configured logging pipeline - exists.
        Console.WriteLine(
            $"[Corevia.Kit.DatabaseConnection] Database provider resolved to '{provider}' " +
            $"(raw value '{rawValue}' from {source}).");

        var migrationsAssemblyName = typeof(TContext).Assembly.GetName().Name!;

        services.AddDbContext<TContext>(optionsBuilder =>
        {
            if (provider == DatabaseProviderKind.SqlServer)
            {
                var settings = DatabaseConnectionSettingsResolver.Resolve(configuration, options.SqlServer);
                optionsBuilder.UseCoreviaSqlServer(settings, options.CommandTimeoutSeconds, options.EnableRetryOnFailure);
            }
            else
            {
                var settings = DatabaseConnectionSettingsResolver.Resolve(configuration, options.Postgres);
                optionsBuilder.UseCoreviaPostgres(settings, migrationsAssemblyName, options.EnableRetryOnFailure);
            }
        });

        return services;
    }
}
