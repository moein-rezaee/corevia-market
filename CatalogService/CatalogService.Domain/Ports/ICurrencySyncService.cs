namespace CatalogService.Domain.Ports;

public interface ICurrencySyncService
{
    Task SyncCurrenciesAsync(CancellationToken cancellationToken);
}
