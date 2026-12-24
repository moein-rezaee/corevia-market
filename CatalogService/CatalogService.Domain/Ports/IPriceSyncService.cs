using System.Threading;
using System.Threading.Tasks;

namespace CatalogService.Domain.Ports;

public interface IPriceSyncService
{
    Task SyncAsync(CancellationToken cancellationToken);
}
