using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MessagingExtension.Abstractions;
using MessagingExtension.Core.Options;

namespace MessagingExtension.Core;

public class DefaultMessagingProvider : IMessagingProvider
{
	private readonly IMessagingProviderFactory _factory;
	private readonly IOptions<DefaultProviderOptions> _options;
	private readonly ILogger<DefaultMessagingProvider> _logger;

	public DefaultMessagingProvider(
	    IMessagingProviderFactory factory,
	    IOptions<DefaultProviderOptions> options,
	    ILogger<DefaultMessagingProvider> logger)
	{
		_factory = factory;
		_options = options;
		_logger = logger;
	}

	public Task<MessagingResult> PublishAsync(MessagingMessage message, CancellationToken cancellationToken = default)
	{
		var providerName = _options.Value.DefaultProvider?.Trim() ?? "RabbitMQ";
		_logger.LogDebug("Selecting Messaging provider: {Provider}", providerName);
		var provider = _factory.GetDefault();
		return provider.PublishAsync(message, cancellationToken);
	}
}
