using System;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using CacheExtension.Abstractions;

namespace CacheExtension.Core;

public class CacheCrypto : ICacheCrypto
{
    private readonly byte[] _keyBytes; // 32 bytes derived from provided key

    public CacheCrypto(IOptions<CacheEncryptionOptions> options)
    {
        var key = options.Value.Key ?? string.Empty;
        if (string.IsNullOrWhiteSpace(key))
        {
            // Keep empty to signal disabled; methods will throw if used without key
            _keyBytes = Array.Empty<byte>();
        }
        else
        {
            // Derive a 256-bit key from any string using SHA256
            using var sha = SHA256.Create();
            _keyBytes = sha.ComputeHash(Encoding.UTF8.GetBytes(key));
        }
    }

    public string EncryptToBase64(string plaintext)
    {
        if (_keyBytes.Length == 0)
            throw new InvalidOperationException("CACHE_ENCRYPTION_KEY is not configured.");

        using var aes = Aes.Create();
        aes.Key = _keyBytes;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.GenerateIV();

        using var encryptor = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        // Prefix IV to ciphertext: [IV||CIPHER]
        var payload = new byte[aes.IV.Length + cipherBytes.Length];
        Buffer.BlockCopy(aes.IV, 0, payload, 0, aes.IV.Length);
        Buffer.BlockCopy(cipherBytes, 0, payload, aes.IV.Length, cipherBytes.Length);
        return Convert.ToBase64String(payload);
    }

    public string DecryptFromBase64(string base64Ciphertext)
    {
        if (_keyBytes.Length == 0)
            throw new InvalidOperationException("CACHE_ENCRYPTION_KEY is not configured.");

        var payload = Convert.FromBase64String(base64Ciphertext);
        using var aes = Aes.Create();
        aes.Key = _keyBytes;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        var ivLength = aes.BlockSize / 8; // 16 bytes for AES
        if (payload.Length < ivLength)
            throw new InvalidOperationException("Invalid encrypted payload.");

        var iv = new byte[ivLength];
        var cipherBytes = new byte[payload.Length - ivLength];
        Buffer.BlockCopy(payload, 0, iv, 0, ivLength);
        Buffer.BlockCopy(payload, ivLength, cipherBytes, 0, cipherBytes.Length);
        aes.IV = iv;

        using var decryptor = aes.CreateDecryptor();
        var plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
        return Encoding.UTF8.GetString(plainBytes);
    }
}

