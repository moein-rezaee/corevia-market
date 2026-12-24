using BusinessIdExtension.Abstractions;

namespace BusinessIdExtension.Core;

public static class BusinessIdExtensions
{
    public static string? ToBusinessId(this int? providerId, IBusinessIdEncoder encoder, string entity)
        => providerId.HasValue ? encoder.ToBusinessId(entity, providerId.Value) : null;
}

