using System.Collections.Concurrent;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Ports;

namespace NotificationService.Infrastructure.Repositories;

/// <summary>
/// In-memory implementation of push preferences repository
/// For production, replace with a database-backed implementation
/// </summary>
public class InMemoryPushPreferencesRepository : IPushPreferencesRepository
{
    private readonly ConcurrentDictionary<Guid, PushNotificationPreferences> _preferences = new();

    /// <inheritdoc />
    public Task<PushNotificationPreferences?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        _preferences.TryGetValue(userId, out var preferences);
        return Task.FromResult(preferences);
    }

    /// <inheritdoc />
    public Task<PushNotificationPreferences> UpsertAsync(PushNotificationPreferences preferences, CancellationToken cancellationToken = default)
    {
        if (preferences.Id == Guid.Empty)
        {
            preferences.Id = Guid.NewGuid();
        }
        
        preferences.UpdatedAt = DateTime.UtcNow;
        _preferences[preferences.UserId] = preferences;
        
        return Task.FromResult(preferences);
    }

    /// <inheritdoc />
    public Task<bool> DeleteByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var removed = _preferences.TryRemove(userId, out _);
        return Task.FromResult(removed);
    }
}
