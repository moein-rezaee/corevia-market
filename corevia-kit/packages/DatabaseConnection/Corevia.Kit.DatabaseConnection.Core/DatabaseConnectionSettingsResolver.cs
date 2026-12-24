using Corevia.Kit.DatabaseConnection.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Corevia.Kit.DatabaseConnection.Core;

internal static class DatabaseConnectionSettingsResolver
{
    public static DatabaseConnectionSettings Resolve(
        IConfiguration configuration,
        DatabaseConnectionSettingsResolverOptions options)
    {
        return new DatabaseConnectionSettings
        {
            Host = ResolveValue(configuration, options.HostKeys) ?? options.HostDefault,
            Port = ResolveValue(configuration, options.PortKeys) ?? options.PortDefault,
            Database = ResolveValue(configuration, options.DatabaseKeys) ?? options.DatabaseDefault,
            Username = ResolveValue(configuration, options.UsernameKeys) ?? options.UsernameDefault,
            Password = ResolveValue(configuration, options.PasswordKeys) ?? options.PasswordDefault,
        };
    }

    private static string? ResolveValue(IConfiguration configuration, IReadOnlyList<string> keys)
        => keys
            .Select(key => configuration[key])
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
}
