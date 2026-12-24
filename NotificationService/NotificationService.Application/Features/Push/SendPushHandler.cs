using MediatR;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Ports;

namespace NotificationService.Application.Features.Push;

/// <summary>
/// Handler for sending push notifications
/// </summary>
public class SendPushHandler : IRequestHandler<SendPushCommand, SendPushResult>
{
    private readonly IPushNotificationProvider _pushProvider;
    private readonly IPushPreferencesRepository _preferencesRepository;

    public SendPushHandler(
        IPushNotificationProvider pushProvider,
        IPushPreferencesRepository preferencesRepository)
    {
        _pushProvider = pushProvider;
        _preferencesRepository = preferencesRepository;
    }

    public async Task<SendPushResult> Handle(SendPushCommand request, CancellationToken cancellationToken)
    {
        var payload = new PushNotificationPayload
        {
            Title = request.Title,
            Body = request.Body,
            Url = request.Url,
            Icon = request.Icon,
            Image = request.Image,
            Category = request.Category,
            Data = request.Data,
            Actions = request.Actions
        };

        int sentCount;

        if (request.Broadcast)
        {
            // Send to all subscribers
            sentCount = await _pushProvider.BroadcastAsync(payload, cancellationToken);
        }
        else if (request.UserId.HasValue)
        {
            // Check user preferences if category is specified
            if (!string.IsNullOrEmpty(request.Category))
            {
                var preferences = await _preferencesRepository.GetByUserIdAsync(request.UserId.Value, cancellationToken);
                if (preferences != null && !ShouldSendForCategory(preferences, request.Category))
                {
                    return new SendPushResult
                    {
                        Success = true,
                        SentCount = 0,
                        FailedCount = 0,
                        Message = "کاربر این نوع اعلان را غیرفعال کرده است"
                    };
                }
            }

            // Send to specific user
            sentCount = await _pushProvider.SendToUserAsync(request.UserId.Value, payload, cancellationToken);
        }
        else
        {
            return new SendPushResult
            {
                Success = false,
                SentCount = 0,
                FailedCount = 0,
                Message = "باید UserId یا Broadcast مشخص شود"
            };
        }

        return new SendPushResult
        {
            Success = sentCount > 0,
            SentCount = sentCount,
            FailedCount = 0,
            Message = sentCount > 0 
                ? $"{sentCount} اعلان ارسال شد" 
                : "هیچ اشتراک فعالی یافت نشد"
        };
    }

    private static bool ShouldSendForCategory(PushNotificationPreferences preferences, string category)
    {
        return category.ToLowerInvariant() switch
        {
            "orders" or "order" => preferences.Orders,
            "discounts" or "discount" or "promotion" => preferences.Discounts,
            "stock" or "availability" => preferences.Stock,
            "news" or "update" => preferences.News,
            _ => true // Unknown categories are sent by default
        };
    }
}
