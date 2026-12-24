using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.SepidarDB.Data;
using CustomerService.Infrastructure.SepidarDB.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SqlServerConnection;

namespace CustomerService.Infrastructure.SepidarDB;

public static class DependencyInjection
{
    public static IServiceCollection AddSepidarDbProvider(this IServiceCollection services, IConfiguration configuration)
    {
        // Build connection string from environment variables
        var host = configuration["SQLSERVER_HOST"] ?? "localhost";
        var port = configuration["SQLSERVER_PORT"] ?? "1433";
        var user = configuration["SQLSERVER_USER"];
        var password = configuration["SQLSERVER_PASSWORD"];
        var database = configuration["SQLSERVER_DB"] ?? "Sepidar01";

        var connectionString = SqlServerConnectionStringFactory.Build(host, port, database, user, password);

        // Configure SepidarDb Options
        services.Configure<SepidarDbOptions>(opts =>
        {
            configuration.GetSection("SepidarDb").Bind(opts);
            configuration.GetSection("ServiceProvider:SepidarDb").Bind(opts);
            opts.ConnectionString = connectionString;

            var providerName = configuration["SEPIDAR_PROVIDER_NAME"] ?? opts.ProviderName;
            if (!string.IsNullOrWhiteSpace(providerName))
            {
                opts.ProviderName = providerName;
            }
        });

        // Register DbContext
        services.AddDbContext<SepidarDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.CommandTimeout(
                    configuration.GetValue<int?>("SepidarDb:CommandTimeoutSeconds") ?? 30);
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            });
        });

        services.AddScoped<SepidarDbWriteCoordinator>();

        // Register Repositories
        services.AddScoped<ICustomerRepository, SepidarDbCustomerRepository>();
        services.AddScoped<ICustomerCategoryRepository, SepidarDbCustomerCategoryRepository>();
        services.AddScoped<ICustomerPhoneRepository, SepidarDbCustomerPhoneRepository>();
        services.AddScoped<ICustomerAddressRepository, SepidarDbCustomerAddressRepository>();
        services.AddScoped<ICityRepository, SepidarDbCityRepository>();
        services.AddScoped<IProvinceRepository, SepidarDbProvinceRepository>();
        services.AddScoped<ICountryRepository, SepidarDbCountryRepository>();

        return services;
    }
}
