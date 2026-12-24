using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace BusinessIdExtension.Core;

public static class BusinessIdGenerator
{
    // سکرت مشترک بین تمام سرویس‌ها برای پایدار نگه‌داشتن الگوریتم
    private static readonly byte[] Secret = Encoding.UTF8.GetBytes("OnlineShop.BusinessId.Secret.v1");

    public static string ToBusinessId(string provider, string entity, int providerId)
    {
        var hash = ComputeHash(provider, entity);

        Span<byte> bytes = stackalloc byte[16];
        // bytes[0..4): providerId رمز شده با hash
        BinaryPrimitives.WriteUInt32BigEndian(bytes[..4], (uint)providerId ^ hash);
        // bytes[4..8): خود hash برای ولیدیشن و بازگشت
        BinaryPrimitives.WriteUInt32BigEndian(bytes[4..8], hash);

        // bytes[8..16): مشتقی از قبلی‌ها برای توزیع بهتر بیت‌ها
        using var sha = SHA256.Create();
        var extra = sha.ComputeHash(bytes[..8].ToArray());
        extra.AsSpan(0, 8).CopyTo(bytes[8..16]);

        return new Guid(bytes).ToString();
    }

    /// <summary>
    /// تلاش برای استخراج providerId از روی BusinessId، با فرض provider/entity مشخص.
    /// در صورت ناسازگاری hash مقدار null برمی‌گرداند.
    /// </summary>
    public static int? TryGetProviderId(string provider, string entity, Guid businessId)
    {
        Span<byte> bytes = stackalloc byte[16];
        if (!businessId.TryWriteBytes(bytes))
        {
            return null;
        }

        var encoded = BinaryPrimitives.ReadUInt32BigEndian(bytes[..4]);
        var storedHash = BinaryPrimitives.ReadUInt32BigEndian(bytes[4..8]);
        var expectedHash = ComputeHash(provider, entity);

        if (storedHash != expectedHash)
        {
            return null;
        }

        var value = encoded ^ storedHash;
        return unchecked((int)value);
    }

    public static int? TryGetProviderId(string provider, string entity, string businessId)
    {
        if (!Guid.TryParse(businessId, out var guid))
        {
            return null;
        }

        return TryGetProviderId(provider, entity, guid);
    }

    private static uint ComputeHash(string provider, string entity)
    {
        using var sha = SHA256.Create();
        var input = $"{provider}:{entity}:{Convert.ToBase64String(Secret)}";
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = sha.ComputeHash(bytes);
        return BinaryPrimitives.ReadUInt32BigEndian(hash.AsSpan(0, 4));
    }
}
