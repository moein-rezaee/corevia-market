using System;

namespace CacheExtension.Abstractions;

public interface ICacheCrypto
{
    string EncryptToBase64(string plaintext);
    string DecryptFromBase64(string base64Ciphertext);
}

