using MediatR;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Ports;

namespace NotificationService.Application.Features.Push;

/// <summary>
/// Handler for subscribing devices to push notifications
/// </summary>
public class SubscribePushHandler : IRequestHandler<SubscribePushCommand, SubscribePushResult>
{
    private readonly IPushSubscriptionRepository _subscriptionRepository;

    public SubscribePushHandler(IPushSubscriptionRepository subscriptionRepository)
    {
        _subscriptionRepository = subscriptionRepository;
    }

    public async Task<SubscribePushResult> Handle(SubscribePushCommand request, CancellationToken cancellationToken)
    {
        // Check if subscription already exists
        var existing = await _subscriptionRepository.GetByEndpointAsync(request.Endpoint, cancellationToken);
        
        if (existing != null)
        {
            // Update existing subscription
            existing.UserId = request.UserId;
            existing.PhoneNumber = request.PhoneNumber;
            existing.P256dh = request.P256dh;
            existing.Auth = request.Auth;
            existing.ExpirationTime = request.ExpirationTime;
            existing.UserAgent = request.UserAgent;
            existing.Platform = request.Platform;
            existing.IsActive = true;
            
            await _subscriptionRepository.UpdateAsync(existing, cancellationToken);
            
            return new SubscribePushResult
            {
                Success = true,
                Message = "اشتراک به‌روزرسانی شد",
                SubscriptionId = existing.Id
            };
        }

        // Create new subscription
        var subscription = new PushSubscription
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            PhoneNumber = request.PhoneNumber,
            Endpoint = request.Endpoint,
            P256dh = request.P256dh,
            Auth = request.Auth,
            ExpirationTime = request.ExpirationTime,
            UserAgent = request.UserAgent,
            Platform = request.Platform,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        await _subscriptionRepository.AddAsync(subscription, cancellationToken);

        return new SubscribePushResult
        {
            Success = true,
            Message = "اشتراک با موفقیت ثبت شد",
            SubscriptionId = subscription.Id
        };
    }
}
