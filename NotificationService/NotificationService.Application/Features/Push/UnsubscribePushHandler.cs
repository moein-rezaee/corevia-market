using MediatR;
using NotificationService.Domain.Ports;

namespace NotificationService.Application.Features.Push;

/// <summary>
/// Handler for unsubscribing devices from push notifications
/// </summary>
public class UnsubscribePushHandler : IRequestHandler<UnsubscribePushCommand, UnsubscribePushResult>
{
    private readonly IPushSubscriptionRepository _subscriptionRepository;

    public UnsubscribePushHandler(IPushSubscriptionRepository subscriptionRepository)
    {
        _subscriptionRepository = subscriptionRepository;
    }

    public async Task<UnsubscribePushResult> Handle(UnsubscribePushCommand request, CancellationToken cancellationToken)
    {
        var deleted = await _subscriptionRepository.DeleteByEndpointAsync(request.Endpoint, cancellationToken);
        
        if (deleted)
        {
            return new UnsubscribePushResult
            {
                Success = true,
                Message = "اشتراک با موفقیت لغو شد"
            };
        }

        return new UnsubscribePushResult
        {
            Success = false,
            Message = "اشتراکی یافت نشد"
        };
    }
}
