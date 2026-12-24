using System.Threading;
using System.Threading.Tasks;

namespace CatalogService.Domain.Ports;

public interface IProductMediaWarmupService
{
    Task WarmupNextBatchAsync(CancellationToken cancellationToken);
}

