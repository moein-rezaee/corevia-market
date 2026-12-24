using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MessagingExtension.Abstractions;
using MessagingExtension.Core.Options;
using MessagingExtension.Provider.RabbitMQ;

namespace MessagingExtension.Core;

public class MessagingProviderFactory : IMessagingProviderFactory
{
	private readonly DefaultProviderOptions _options;
	private readonly RabbitMqMessagingProvider? _rabbitMq;
	private readonly ILogger<MessagingProviderFactory> _logger;

	public MessagingProviderFactory(
	    IOptions<DefaultProviderOptions> options,
	    IServiceProvider serviceProvider,
	    ILogger<MessagingProviderFactory> logger)
	{
		_options = options.Value;
		_logger = logger;
		_rabbitMq = serviceProvider.GetService<RabbitMqMessagingProvider>();
	}

	public IMessagingProvider GetDefault() => MapNameToKind(_options.DefaultProvider) switch
	{
		MessagingProviderKind.RabbitMQ => _rabbitMq ?? throw new InvalidOperationException("RabbitMQ provider is not configured."),
		_ => _rabbitMq ?? throw new InvalidOperationException("RabbitMQ provider is not configured.")
	};

	public IMessagingProvider Get(MessagingProviderKind kind) => kind switch
	{
		MessagingProviderKind.RabbitMQ => _rabbitMq ?? throw new InvalidOperationException("RabbitMQ provider is not configured."),
		_ => _rabbitMq ?? throw new InvalidOperationException("Default provider is not configured.")
	};

	public IEnumerable<IMessagingProvider> GetAll()
	{
		if (_rabbitMq is not null) yield return _rabbitMq;
	}

	private static MessagingProviderKind MapNameToKind(string? name)
	{
		return (name ?? string.Empty).Trim().Equals("RabbitMQ", StringComparison.OrdinalIgnoreCase)
		    ? MessagingProviderKind.RabbitMQ
		    : MessagingProviderKind.RabbitMQ;
	}
}
