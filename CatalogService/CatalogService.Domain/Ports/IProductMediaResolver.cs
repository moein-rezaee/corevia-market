using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Entities;

namespace CatalogService.Domain.Ports;

public interface IProductMediaResolver
{
    Task<IReadOnlyCollection<ProductMedia>?> GetCachedAsync(string productCode, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ProductMedia>> ResolveAndCacheAsync(string productCode, CancellationToken cancellationToken);
}

