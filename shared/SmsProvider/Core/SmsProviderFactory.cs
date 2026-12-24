using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmsExtension.Abstractions;
using SmsExtension.Provider.Kavenegar;
using SmsExtension.Provider.Farapayamak;

namespace SmsExtension.Core;

public class SmsProviderFactory : ISmsProviderFactory
{
    private readonly DefaultProviderOptions _options;
    private readonly KavenegarSmsProvider? _kavenegar;
    private readonly FarapayamakSmsProvider? _farapayamak;
    private readonly ILogger<SmsProviderFactory> _logger;

    public SmsProviderFactory(
        IOptions<DefaultProviderOptions> options,
        IServiceProvider serviceProvider,
        ILogger<SmsProviderFactory> logger)
    {
        _options = options.Value;
        _logger = logger;
        _kavenegar = serviceProvider.GetService<KavenegarSmsProvider>();
        _farapayamak = serviceProvider.GetService<FarapayamakSmsProvider>();
    }

    public ISmsProvider GetDefault() => MapNameToKind(_options.DefaultProvider) switch
    {
        SmsProviderKind.Kavenegar => _kavenegar ?? throw new InvalidOperationException("Kavenegar provider is not configured."),
        _ => _farapayamak ?? throw new InvalidOperationException("Farapayamak provider is not configured.")
    };

    public ISmsProvider Get(SmsProviderKind kind) => kind switch
    {
        SmsProviderKind.Kavenegar => _kavenegar ?? throw new InvalidOperationException("Kavenegar provider is not configured."),
        SmsProviderKind.Farapayamak => _farapayamak ?? throw new InvalidOperationException("Farapayamak provider is not configured."),
        _ => _farapayamak ?? throw new InvalidOperationException("Default provider is not configured.")
    };

    public IEnumerable<ISmsProvider> GetAll()
    {
        if (_kavenegar is not null) yield return _kavenegar;
        if (_farapayamak is not null) yield return _farapayamak;
    }

    private static SmsProviderKind MapNameToKind(string? name)
    {
        return (name ?? string.Empty).Trim().Equals("Kavenegar", System.StringComparison.OrdinalIgnoreCase)
            ? SmsProviderKind.Kavenegar
            : SmsProviderKind.Farapayamak;
    }
}
