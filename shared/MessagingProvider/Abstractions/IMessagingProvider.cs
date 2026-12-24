using System.Threading;
using System.Threading.Tasks;
using MessagingExtension.Core;

namespace MessagingExtension.Abstractions;

public interface IMessagingProvider
{
	Task<MessagingResult> PublishAsync(MessagingMessage message, CancellationToken cancellationToken = default);
}
