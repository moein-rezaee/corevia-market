using System.Security.Cryptography;
using System.Text;

namespace PushNotificationExtension.WebPush;

/// <summary>
/// VAPID (Voluntary Application Server Identification) helper
/// RFC 8292 compliant implementation
/// </summary>
public static class VapidHelper
{
    /// <summary>
    /// Generate new VAPID key pair
    /// </summary>
    public static (string PublicKey, string PrivateKey) GenerateVapidKeys()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var parameters = ecdsa.ExportParameters(true);
        
        // Public key is 65 bytes: 0x04 + X (32 bytes) + Y (32 bytes)
        var publicKeyBytes = new byte[65];
        publicKeyBytes[0] = 0x04;
        Array.Copy(parameters.Q.X!, 0, publicKeyBytes, 1, 32);
        Array.Copy(parameters.Q.Y!, 0, publicKeyBytes, 33, 32);
        
        // Private key is just D (32 bytes)
        var privateKeyBytes = parameters.D!;
        
        return (
            Base64UrlEncode(publicKeyBytes),
            Base64UrlEncode(privateKeyBytes)
        );
    }
    
    /// <summary>
    /// Create VAPID JWT authorization header
    /// </summary>
    public static string CreateVapidAuthorizationHeader(
        string audience, 
        string subject, 
        string publicKey, 
        string privateKey,
        int expiration = 12 * 60 * 60) // 12 hours default
    {
        var header = new
        {
            typ = "JWT",
            alg = "ES256"
        };
        
        var payload = new
        {
            aud = audience,
            exp = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + expiration,
            sub = subject
        };
        
        var headerJson = System.Text.Json.JsonSerializer.Serialize(header);
        var payloadJson = System.Text.Json.JsonSerializer.Serialize(payload);
        
        var headerBase64 = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        var payloadBase64 = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        
        var dataToSign = $"{headerBase64}.{payloadBase64}";
        
        // Sign with ES256 (ECDSA with P-256 and SHA-256)
        var signature = SignES256(dataToSign, privateKey);
        
        var jwt = $"{dataToSign}.{signature}";
        var vapidPublicKey = publicKey;
        
        return $"vapid t={jwt}, k={vapidPublicKey}";
    }
    
    private static string SignES256(string data, string privateKeyBase64Url)
    {
        var privateKeyBytes = Base64UrlDecode(privateKeyBase64Url);
        
        using var ecdsa = ECDsa.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            D = privateKeyBytes
        });
        
        var dataBytes = Encoding.UTF8.GetBytes(data);
        var signatureBytes = ecdsa.SignData(dataBytes, HashAlgorithmName.SHA256);
        
        // Convert from DER format to raw R||S format (64 bytes)
        var rawSignature = ConvertDerToRaw(signatureBytes);
        
        return Base64UrlEncode(rawSignature);
    }
    
    private static byte[] ConvertDerToRaw(byte[] derSignature)
    {
        // DER format: 0x30 [length] 0x02 [r-length] [r] 0x02 [s-length] [s]
        // Raw format: R (32 bytes) || S (32 bytes)
        
        var rawSignature = new byte[64];
        
        int offset = 3; // Skip 0x30 [length] 0x02
        int rLength = derSignature[offset++];
        
        if (rLength <= 32)
        {
            Array.Copy(derSignature, offset, rawSignature, 32 - rLength, rLength);
        }
        else
        {
            Array.Copy(derSignature, offset + 1, rawSignature, 0, 32);
        }
        
        offset += rLength + 1; // Skip R value and 0x02
        int sLength = derSignature[offset++];
        
        if (sLength <= 32)
        {
            Array.Copy(derSignature, offset, rawSignature, 64 - sLength, sLength);
        }
        else
        {
            Array.Copy(derSignature, offset + 1, rawSignature, 32, 32);
        }
        
        return rawSignature;
    }
    
    public static string Base64UrlEncode(byte[] data)
    {
        return Convert.ToBase64String(data)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
    
    public static byte[] Base64UrlDecode(string base64Url)
    {
        var base64 = base64Url
            .Replace('-', '+')
            .Replace('_', '/');
        
        // Add padding
        switch (base64.Length % 4)
        {
            case 2: base64 += "=="; break;
            case 3: base64 += "="; break;
        }
        
        return Convert.FromBase64String(base64);
    }
}
