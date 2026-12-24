using MediatR;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Ports;

namespace NotificationService.Application.Features.Push;

/// <summary>
/// Handler for getting user notification preferences
/// </summary>
public class GetPreferencesHandler : IRequestHandler<GetPreferencesQuery, GetPreferencesResult>
{
    private readonly IPushPreferencesRepository _preferencesRepository;

    public GetPreferencesHandler(IPushPreferencesRepository preferencesRepository)
    {
        _preferencesRepository = preferencesRepository;
    }

    public async Task<GetPreferencesResult> Handle(GetPreferencesQuery request, CancellationToken cancellationToken)
    {
        var preferences = await _preferencesRepository.GetByUserIdAsync(request.UserId, cancellationToken);

        if (preferences == null)
        {
            // Return default preferences
            return new GetPreferencesResult
            {
                Found = false,
                Preferences = new PushNotificationPreferences
                {
                    UserId = request.UserId,
                    Orders = true,
                    Discounts = true,
                    Stock = false,
                    News = false
                }
            };
        }

        return new GetPreferencesResult
        {
            Found = true,
            Preferences = preferences
        };
    }
}
