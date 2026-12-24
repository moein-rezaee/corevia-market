namespace CustomerService.Domain.Ports;

public interface ICustomerSyncService
{
    Task SyncCustomersAsync(CancellationToken cancellationToken);
    Task SyncCategoriesAsync(CancellationToken cancellationToken);
    Task SyncAdministrativeDivisionsAsync(CancellationToken cancellationToken);
}
