using System.Security.Cryptography;
using System.Text;

namespace PushNotificationExtension.WebPush;

/// <summary>
/// Web Push Encryption (RFC 8291) implementation
/// aes128gcm content encoding
/// </summary>
public static class WebPushEncryption
{
    private static readonly byte[] AesGcmInfo = Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0");
    private static readonly byte[] NonceInfo = Encoding.ASCII.GetBytes("Content-Encoding: nonce\0");
    
    /// <summary>
    /// Encrypt push message payload for Web Push
    /// </summary>
    /// <param name="payload">Message payload (JSON string)</param>
    /// <param name="p256dhBase64Url">Client public key (Base64 URL encoded)</param>
    /// <param name="authBase64Url">Auth secret (Base64 URL encoded)</param>
    /// <returns>Encrypted payload and server public key</returns>
    public static (byte[] EncryptedPayload, byte[] ServerPublicKey) Encrypt(
        string payload, 
        string p256dhBase64Url, 
        string authBase64Url)
    {
        var payloadBytes = Encoding.UTF8.GetBytes(payload);
        var clientPublicKey = VapidHelper.Base64UrlDecode(p256dhBase64Url);
        var authSecret = VapidHelper.Base64UrlDecode(authBase64Url);
        
        // Generate server key pair
        using var serverEcdh = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var serverPublicKeyParams = serverEcdh.ExportParameters(false);
        
        // Server public key: 0x04 + X + Y (65 bytes)
        var serverPublicKey = new byte[65];
        serverPublicKey[0] = 0x04;
        Array.Copy(serverPublicKeyParams.Q.X!, 0, serverPublicKey, 1, 32);
        Array.Copy(serverPublicKeyParams.Q.Y!, 0, serverPublicKey, 33, 32);
        
        // Import client public key for ECDH
        using var clientEcdh = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint
            {
                X = clientPublicKey[1..33],
                Y = clientPublicKey[33..65]
            }
        });
        
        // Derive shared secret using ECDH
        var sharedSecret = serverEcdh.DeriveKeyMaterial(clientEcdh.PublicKey);
        
        // Generate salt (16 bytes)
        var salt = RandomNumberGenerator.GetBytes(16);
        
        // Derive PRK using HKDF with auth secret
        var prkInfo = CreateInfo("WebPush: info\0", clientPublicKey, serverPublicKey);
        var prk = HkdfExtract(authSecret, sharedSecret);
        var ikm = HkdfExpand(prk, prkInfo, 32);
        
        // Derive content encryption key and nonce
        var prkForCek = HkdfExtract(salt, ikm);
        var cek = HkdfExpand(prkForCek, AesGcmInfo, 16);
        var nonce = HkdfExpand(prkForCek, NonceInfo, 12);
        
        // Encrypt payload using AES-128-GCM
        // Add padding: 0x02 delimiter followed by payload
        var paddedPayload = new byte[payloadBytes.Length + 1];
        paddedPayload[0] = 0x02; // Padding delimiter
        Array.Copy(payloadBytes, 0, paddedPayload, 1, payloadBytes.Length);
        
        var ciphertext = new byte[paddedPayload.Length + 16]; // +16 for auth tag
        var tag = new byte[16];
        
        using var aesGcm = new AesGcm(cek, 16);
        aesGcm.Encrypt(nonce, paddedPayload, ciphertext.AsSpan(0, paddedPayload.Length), tag);
        
        // Append tag to ciphertext
        Array.Copy(tag, 0, ciphertext, paddedPayload.Length, 16);
        
        // Build final encrypted payload (aes128gcm format)
        // Header: salt (16) + record size (4) + key length (1) + server public key (65)
        var recordSize = 4096u; // Standard record size
        var header = new byte[86];
        Array.Copy(salt, 0, header, 0, 16);
        header[16] = (byte)(recordSize >> 24);
        header[17] = (byte)(recordSize >> 16);
        header[18] = (byte)(recordSize >> 8);
        header[19] = (byte)recordSize;
        header[20] = 65; // Server public key length
        Array.Copy(serverPublicKey, 0, header, 21, 65);
        
        var encryptedPayload = new byte[header.Length + ciphertext.Length];
        Array.Copy(header, 0, encryptedPayload, 0, header.Length);
        Array.Copy(ciphertext, 0, encryptedPayload, header.Length, ciphertext.Length);
        
        return (encryptedPayload, serverPublicKey);
    }
    
    private static byte[] CreateInfo(string type, byte[] clientPublicKey, byte[] serverPublicKey)
    {
        var typeBytes = Encoding.ASCII.GetBytes(type);
        var info = new byte[typeBytes.Length + clientPublicKey.Length + serverPublicKey.Length + 4];
        
        var offset = 0;
        Array.Copy(typeBytes, 0, info, offset, typeBytes.Length);
        offset += typeBytes.Length;
        
        // Client public key with length prefix (2 bytes big-endian)
        info[offset++] = 0;
        info[offset++] = 65;
        Array.Copy(clientPublicKey, 0, info, offset, 65);
        offset += 65;
        
        // Server public key with length prefix
        info[offset++] = 0;
        info[offset++] = 65;
        Array.Copy(serverPublicKey, 0, info, offset, 65);
        
        return info;
    }
    
    private static byte[] HkdfExtract(byte[] salt, byte[] ikm)
    {
        using var hmac = new HMACSHA256(salt);
        return hmac.ComputeHash(ikm);
    }
    
    private static byte[] HkdfExpand(byte[] prk, byte[] info, int length)
    {
        using var hmac = new HMACSHA256(prk);
        
        var result = new byte[length];
        var t = Array.Empty<byte>();
        var counter = 1;
        var offset = 0;
        
        while (offset < length)
        {
            var input = new byte[t.Length + info.Length + 1];
            Array.Copy(t, 0, input, 0, t.Length);
            Array.Copy(info, 0, input, t.Length, info.Length);
            input[^1] = (byte)counter;
            
            t = hmac.ComputeHash(input);
            
            var copyLength = Math.Min(t.Length, length - offset);
            Array.Copy(t, 0, result, offset, copyLength);
            offset += copyLength;
            counter++;
        }
        
        return result;
    }
}
