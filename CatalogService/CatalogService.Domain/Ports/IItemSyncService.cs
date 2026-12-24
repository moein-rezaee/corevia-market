using System.Threading;
using System.Threading.Tasks;

namespace CatalogService.Domain.Ports;

public interface IItemSyncService
{
    Task SyncItemsAsync(CancellationToken cancellationToken);
}
