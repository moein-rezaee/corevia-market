namespace CatalogService.Domain.Ports;

public interface IUnitSyncService
{
    Task SyncUnitsAsync(CancellationToken cancellationToken);
}
