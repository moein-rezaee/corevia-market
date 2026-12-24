using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;

namespace CatalogService.Domain.Ports;

public interface IPriceRepository
{
    Task<IReadOnlyCollection<Price>> GetAllAsync(bool applyCurrentFiscalYear, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Price>> GetAllLiveAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Current prices of the given items only. Returns null when the provider has no
    /// targeted lookup, so the caller falls back to the full read.
    /// </summary>
    Task<IReadOnlyCollection<Price>?> GetForItemsAsync(IReadOnlyCollection<string> itemIds, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyCollection<Price>?>(null);

    Task<PagedResult<Price>> GetPagedAsync(
        PriceFilter filter,
        PriceSort sort,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken);

    Task<Price?> GetByIdAsync(string id, CancellationToken cancellationToken);
}
