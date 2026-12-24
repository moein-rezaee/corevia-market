namespace CatalogService.Domain.Ports;

public interface IStockSyncService
{
    Task SyncStocksAsync(CancellationToken cancellationToken);
}
