using CatalogService.Application.Features.Products.Dtos;
using CatalogService.Application.Features.Products.Queries.GetProductById;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Products.Queries.GetProductByCode;

public sealed class GetProductByCodeQueryHandler : IRequestHandler<GetProductByCodeQuery, ProductDto?>
{
    private readonly IProductRepository _repository;
    private readonly IMediator _mediator;

    public GetProductByCodeQueryHandler(IProductRepository repository, IMediator mediator)
    {
        _repository = repository;
        _mediator = mediator;
    }

    public async Task<ProductDto?> Handle(GetProductByCodeQuery request, CancellationToken cancellationToken)
    {
        var product = await _repository.GetByCodeAsync(request.Code, request.StockId, request.ApplyCurrentFiscalYear, cancellationToken).ConfigureAwait(false);
        if (product is null)
        {
            return null;
        }

        // Ensure ByCode output stays exactly aligned with ById output.
        return await _mediator
            .Send(new GetProductByIdQuery(product.Id, request.StockId, request.ApplyCurrentFiscalYear), cancellationToken)
            .ConfigureAwait(false);
    }
}
