using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmsExtension.Abstractions;
using SmsExtension.Core;

namespace SmsExtension.Core;

public class DefaultSmsProvider : ISmsProvider
{
    private readonly ISmsProviderFactory _factory;
    private readonly IOptions<DefaultProviderOptions> _options;
    private readonly ILogger<DefaultSmsProvider> _logger;

    public DefaultSmsProvider(
        ISmsProviderFactory factory,
        IOptions<DefaultProviderOptions> options,
        ILogger<DefaultSmsProvider> logger)
    {
        _factory = factory;
        _options = options;
        _logger = logger;
    }

    public Task<SmsResult> SendAsync(SmsMessage message, CancellationToken cancellationToken = default)
    {
        var providerName = _options.Value.DefaultProvider?.Trim() ?? "Farapayamak";
        _logger.LogDebug("Selecting SMS provider: {Provider}", providerName);
        var provider = _factory.GetDefault();
        return provider.SendAsync(message, cancellationToken);
    }
}
