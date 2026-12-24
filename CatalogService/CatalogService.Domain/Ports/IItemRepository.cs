using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;

namespace CatalogService.Domain.Ports;

public interface IItemRepository
{
	Task<PagedResult<Item>> GetPagedAsync(
	    ItemFilter filter,
	    ItemSort sort,
	    int pageNumber,
	    int pageSize,
	    CancellationToken cancellationToken);

	Task<Item?> GetByIdAsync(string id, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken);

	Task<IReadOnlyCollection<Item>> GetAllAsync(string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken);

	Task<IReadOnlyCollection<Item>> GetAllLiveAsync(CancellationToken cancellationToken);

	/// <summary>
	/// Items whose code contains <paramref name="code"/>, read without loading the whole
	/// catalog. Returns null when the provider has no targeted lookup, so the caller falls
	/// back to the full read.
	/// </summary>
	Task<IReadOnlyCollection<Item>?> FindByCodeAsync(string code, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
		=> Task.FromResult<IReadOnlyCollection<Item>?>(null);
}
