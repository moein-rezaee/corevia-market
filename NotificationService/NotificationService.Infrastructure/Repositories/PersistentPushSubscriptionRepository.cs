using System.Text.Json;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Ports;

namespace NotificationService.Infrastructure.Repositories;

/// <summary>
/// Durable file-backed store for push subscriptions. Deploy the file on persistent storage.
/// </summary>
public sealed class PersistentPushSubscriptionRepository : IPushSubscriptionRepository
{
    private readonly string _filePath;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private Dictionary<string, PushSubscription> _subscriptions;

    public PersistentPushSubscriptionRepository(string filePath)
    {
        _filePath = Path.GetFullPath(string.IsNullOrWhiteSpace(filePath)
            ? Path.Combine(AppContext.BaseDirectory, "data", "push-subscriptions.json")
            : filePath);
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        _subscriptions = Load();
    }

    public async Task<PushSubscription> AddAsync(PushSubscription subscription, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            subscription.Id = subscription.Id == Guid.Empty ? Guid.NewGuid() : subscription.Id;
            subscription.CreatedAt = DateTime.UtcNow;
            _subscriptions[subscription.Endpoint] = subscription;
            await SaveAsync(cancellationToken);
            return subscription;
        }
        finally { _lock.Release(); }
    }

    public async Task<PushSubscription?> GetByEndpointAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try { return _subscriptions.GetValueOrDefault(endpoint); }
        finally { _lock.Release(); }
    }

    public async Task<IEnumerable<PushSubscription>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try { return _subscriptions.Values.Where(s => s.UserId == userId && s.IsActive).ToList(); }
        finally { _lock.Release(); }
    }

    public async Task<IEnumerable<PushSubscription>> GetByPhoneNumberAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try { return _subscriptions.Values.Where(s => s.IsActive && s.PhoneNumber == phoneNumber).ToList(); }
        finally { _lock.Release(); }
    }

    public async Task<IEnumerable<PushSubscription>> GetAllActiveAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try { return _subscriptions.Values.Where(s => s.IsActive).ToList(); }
        finally { _lock.Release(); }
    }

    public async Task<PushSubscription> UpdateAsync(PushSubscription subscription, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            _subscriptions[subscription.Endpoint] = subscription;
            await SaveAsync(cancellationToken);
            return subscription;
        }
        finally { _lock.Release(); }
    }

    public async Task<bool> DeleteByEndpointAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var removed = _subscriptions.Remove(endpoint);
            if (removed) await SaveAsync(cancellationToken);
            return removed;
        }
        finally { _lock.Release(); }
    }

    public async Task<int> DeleteByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var endpoints = _subscriptions.Values.Where(s => s.UserId == userId).Select(s => s.Endpoint).ToList();
            foreach (var endpoint in endpoints) _subscriptions.Remove(endpoint);
            if (endpoints.Count > 0) await SaveAsync(cancellationToken);
            return endpoints.Count;
        }
        finally { _lock.Release(); }
    }

    public async Task<int> DeactivateExpiredAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var expired = _subscriptions.Values.Where(s => s.ExpirationTime.HasValue && s.ExpirationTime <= DateTime.UtcNow).ToList();
            foreach (var subscription in expired) subscription.IsActive = false;
            if (expired.Count > 0) await SaveAsync(cancellationToken);
            return expired.Count;
        }
        finally { _lock.Release(); }
    }

    private Dictionary<string, PushSubscription> Load()
    {
        try
        {
            if (!File.Exists(_filePath)) return new(StringComparer.Ordinal);
            var items = JsonSerializer.Deserialize<List<PushSubscription>>(File.ReadAllText(_filePath), _jsonOptions) ?? [];
            return items.Where(s => !string.IsNullOrWhiteSpace(s.Endpoint))
                .ToDictionary(s => s.Endpoint, StringComparer.Ordinal);
        }
        catch { return new(StringComparer.Ordinal); }
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        var tempPath = _filePath + ".tmp";
        var json = JsonSerializer.Serialize(_subscriptions.Values, _jsonOptions);
        await File.WriteAllTextAsync(tempPath, json, cancellationToken);
        File.Move(tempPath, _filePath, true);
    }
}
