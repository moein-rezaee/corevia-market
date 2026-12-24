using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmsExtension.Abstractions;
using SmsExtension.Core;
using SmsExtension.Provider.Farapayamak;
using SmsExtension.Provider.Kavenegar;

namespace SmsExtension;

public static class DependencyInjection
{
    public static IServiceCollection AddSmsExtension(this IServiceCollection services, IConfiguration configuration)
    {
        // Read provider settings strictly from environment (via IConfiguration)
        var kavApiKey = configuration["KAVENEGAR_API_KEY"];
        var kavSender = configuration["KAVENEGAR_SENDER"];
        var kavenegarConfigured = !string.IsNullOrWhiteSpace(kavApiKey) && !string.IsNullOrWhiteSpace(kavSender);

        var fUser = configuration["FARAPAYAMAK_USERNAME"];
        var fPass = configuration["FARAPAYAMAK_PASSWORD"];
        var fFrom = configuration["FARAPAYAMAK_FROM"] ?? configuration["FARAPAYAMAK_SENDER"];
        var farapayamakConfigured = !string.IsNullOrWhiteSpace(fUser) && !string.IsNullOrWhiteSpace(fPass);

        if (kavenegarConfigured)
        {
            services.Configure<KavenegarOptions>(opt =>
            {
                opt.ApiKey = kavApiKey ?? string.Empty;
                opt.Sender = kavSender ?? string.Empty;
            });
            services.AddScoped<KavenegarSmsProvider>();
        }

        if (farapayamakConfigured)
        {
            services.Configure<FarapayamakOptions>(opt =>
            {
                opt.Username = fUser ?? string.Empty;
                opt.Password = fPass ?? string.Empty;
                opt.From = fFrom ?? string.Empty;
            });
            services.AddScoped<FarapayamakSmsProvider>();
        }

        services.Configure<DefaultProviderOptions>(o =>
        {
            o.DefaultProvider = configuration.GetValue<string>("Sms:DefaultProvider")
                ?? configuration.GetValue<string>("Sms:Provider")
                ?? "Farapayamak";
        });

        // Validate configuration early with clear errors
        var defaultProvider = configuration.GetValue<string>("Sms:DefaultProvider")
            ?? configuration.GetValue<string>("Sms:Provider")
            ?? "Farapayamak";

        if (!kavenegarConfigured && !farapayamakConfigured)
        {
            throw new InvalidOperationException("No SMS provider configured. Provide FARAPAYAMAK_* or KAVENEGAR_* environment variables.");
        }

        if (defaultProvider.Equals("Farapayamak", StringComparison.OrdinalIgnoreCase) && !farapayamakConfigured)
        {
            throw new InvalidOperationException("Default SMS provider 'Farapayamak' is not configured. Set FARAPAYAMAK_USERNAME and FARAPAYAMAK_PASSWORD (FARAPAYAMAK_FROM is required only for non-template send) or change Sms:DefaultProvider.");
        }

        if (defaultProvider.Equals("Kavenegar", StringComparison.OrdinalIgnoreCase) && !kavenegarConfigured)
        {
            throw new InvalidOperationException("Default SMS provider 'Kavenegar' is not configured. Set KAVENEGAR_API_KEY and KAVENEGAR_SENDER or change Sms:DefaultProvider.");
        }

        // Concrete providers are registered conditionally above; factory + default are always available
        services.AddScoped<ISmsProviderFactory, SmsProviderFactory>();
        services.AddScoped<ISmsProvider, DefaultSmsProvider>();

        return services;
    }
}
