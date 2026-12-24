namespace CacheExtension.Core;

public class CacheEncryptionOptions
{
    public string Key { get; set; } = string.Empty; // from env: CACHE_ENCRYPTION_KEY
}

