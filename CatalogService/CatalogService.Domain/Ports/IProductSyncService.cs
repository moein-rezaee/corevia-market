using System.Threading;
using System.Threading.Tasks;

namespace CatalogService.Domain.Ports;

public interface IProductSyncService
{
    Task SyncAsync(CancellationToken cancellationToken);
}
