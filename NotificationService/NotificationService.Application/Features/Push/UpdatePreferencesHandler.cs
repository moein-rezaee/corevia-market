using MediatR;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Ports;

namespace NotificationService.Application.Features.Push;

/// <summary>
/// Handler for updating user notification preferences
/// </summary>
public class UpdatePreferencesHandler : IRequestHandler<UpdatePreferencesCommand, UpdatePreferencesResult>
{
    private readonly IPushPreferencesRepository _preferencesRepository;

    public UpdatePreferencesHandler(IPushPreferencesRepository preferencesRepository)
    {
        _preferencesRepository = preferencesRepository;
    }

    public async Task<UpdatePreferencesResult> Handle(UpdatePreferencesCommand request, CancellationToken cancellationToken)
    {
        var preferences = new PushNotificationPreferences
        {
            UserId = request.UserId,
            Orders = request.Orders,
            Discounts = request.Discounts,
            Stock = request.Stock,
            News = request.News,
            UpdatedAt = DateTime.UtcNow
        };

        var result = await _preferencesRepository.UpsertAsync(preferences, cancellationToken);

        return new UpdatePreferencesResult
        {
            Success = true,
            Message = "تنظیمات با موفقیت ذخیره شد",
            Preferences = result
        };
    }
}
