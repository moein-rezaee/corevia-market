using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using CacheExtension.Abstractions;
using System.Text.Json;

namespace CacheExtension.Memory;

public class MemoryCacheService : ICacheService
{
    private readonly IMemoryCache _cache;
    private readonly ICacheCrypto _crypto;
    private readonly object _sync = new();

    public MemoryCacheService(IMemoryCache cache, ICacheCrypto crypto)
    {
        _cache = cache;
        _crypto = crypto;
    }

    public Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl
        };
        _cache.Set(key, value, options);
        return Task.CompletedTask;
    }

    public Task<bool> TrySetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (_cache.TryGetValue(key, out _))
            {
                return Task.FromResult(false);
            }

            var options = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = ttl
            };
            _cache.Set(key, value, options);
            return Task.FromResult(true);
        }
    }

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        // Avoid generic TryGetValue with nullable causing mismatches for value types (e.g., ValueTuple)
        if (_cache.TryGetValue(key, out var obj) && obj is not null)
        {
            if (obj is T typed)
            {
                return Task.FromResult<T?>(typed);
            }
        }
        return Task.FromResult(default(T?));
    }

    public Task SetEncryptedAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(value);
        var enc = _crypto.EncryptToBase64(json);
        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl
        };
        _cache.Set(key, enc, options);
        return Task.CompletedTask;
    }

    public Task<T?> GetDecryptedAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        if (!_cache.TryGetValue(key, out string? enc) || string.IsNullOrWhiteSpace(enc))
            return Task.FromResult(default(T?));
        try
        {
            var json = _crypto.DecryptFromBase64(enc);
            var value = JsonSerializer.Deserialize<T>(json);
            return Task.FromResult(value);
        }
        catch
        {
            return Task.FromResult(default(T?));
        }
    }

    public Task<bool> RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        _cache.Remove(key);
        return Task.FromResult(true);
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        var exists = _cache.TryGetValue(key, out _);
        return Task.FromResult(exists);
    }
}
