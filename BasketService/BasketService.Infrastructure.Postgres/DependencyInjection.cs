using BasketService.Domain.Ports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BasketService.Infrastructure.Postgres;

public static class DependencyInjection
{
    public static IServiceCollection AddPostgresProvider(this IServiceCollection services, IConfiguration configuration)
    {
        var host = configuration["POSTGRES_HOST"] ?? "postgres";
        var portStr = configuration["POSTGRES_PORT"];
        var port = int.TryParse(portStr, out var p) ? p : 5432;
        var db = configuration["BASKET_POSTGRES_DB"] ?? configuration["POSTGRES_DB"] ?? "basketdb";
        var user = configuration["POSTGRES_USER"] ?? "postgres";
        var password = configuration["POSTGRES_PASSWORD"] ?? "postgres";

        var connectionString = $"Host={host};Port={port};Database={db};Username={user};Password={password};";

        services.AddDbContext<BasketDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IBasketRepository, BasketRepository>();
        services.AddScoped<IDbInitializer, DbInitializer>();

        return services;
    }
}
