namespace CatalogService.Domain.Ports;

public interface ISaleTypeSyncService
{
    Task SyncSaleTypesAsync(CancellationToken cancellationToken);
}
