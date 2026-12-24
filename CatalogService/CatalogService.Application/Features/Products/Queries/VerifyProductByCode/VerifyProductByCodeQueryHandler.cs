using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Products.Queries.VerifyProductByCode;

public sealed class VerifyProductByCodeQueryHandler(IProductRepository productRepository)
    : IRequestHandler<VerifyProductByCodeQuery, ProductVerifyResult?>
{
	private readonly IProductRepository _productRepository = productRepository;

	public async Task<ProductVerifyResult?> Handle(VerifyProductByCodeQuery request, CancellationToken cancellationToken)
	{
		var item = await _productRepository
		    .GetByCodeAsync(request.Code, request.StockId, request.ApplyCurrentFiscalYear, cancellationToken)
		    .ConfigureAwait(false);

		return item is null
		    ? null
		    : new ProductVerifyResult(
		        item.Code,
		        item.IsActive,
		        item.Stock,
		        item.Id,
		        item.Title);
	}
}
