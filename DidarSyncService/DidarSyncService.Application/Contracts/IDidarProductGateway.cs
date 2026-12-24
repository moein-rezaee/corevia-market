using DidarSyncService.Domain.Ports;

namespace DidarSyncService.Application.Contracts;

public interface IDidarProductGateway
{
    Task<DidarProductLookupResult?> FindProductByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    Task<DidarProductUpsertResult> CreateProductAsync(
        DidarProductSyncInput input,
        CancellationToken cancellationToken = default);

    Task<DidarProductUpsertResult> UpdateProductAsync(
        string didarProductId,
        DidarProductSyncInput input,
        CancellationToken cancellationToken = default);
}

public sealed record DidarProductLookupResult(
    string DidarProductId,
    string Code,
    string? Title,
    string? RawPayload);

public sealed record DidarProductUpsertResult(
    string DidarProductId,
    string? RawRequestPayload,
    string? RawResponsePayload);
