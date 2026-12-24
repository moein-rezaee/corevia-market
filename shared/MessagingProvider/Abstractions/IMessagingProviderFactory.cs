using System.Collections.Generic;
using MessagingExtension.Core;

namespace MessagingExtension.Abstractions;

public interface IMessagingProviderFactory
{
	IMessagingProvider GetDefault();
	IMessagingProvider Get(MessagingProviderKind kind);
	IEnumerable<IMessagingProvider> GetAll();
}
