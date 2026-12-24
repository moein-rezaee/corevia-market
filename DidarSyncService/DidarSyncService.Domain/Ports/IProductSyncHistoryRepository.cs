using DidarSyncService.Domain.Entities;

namespace DidarSyncService.Domain.Ports;

public interface IProductSyncHistoryRepository
{
    Task<ProductSyncHistory> AddAsync(ProductSyncHistory entry, CancellationToken cancellationToken = default);
    Task<ProductSyncHistory> UpdateAsync(ProductSyncHistory entry, CancellationToken cancellationToken = default);
    Task<ProductSyncHistory?> GetLatestByProviderProductCodeAsync(string providerProductCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductSyncHistory>> GetLatestFailedReplayCandidatesAsync(int limit = 100, CancellationToken cancellationToken = default);
    Task<bool> HasCompletedInitialSyncAsync(CancellationToken cancellationToken = default);
    Task<int> DeleteOlderThanAsync(DateTimeOffset olderThan, CancellationToken cancellationToken = default);
}
