using CatalogService.Application.Features.Stocks.Dtos;
using CatalogService.Application.Features.Stocks.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Stocks.Queries.GetById;

public sealed class GetStockByIdQueryHandler : IRequestHandler<GetStockByIdQuery, StockDto?>
{
    private readonly IStockRepository _repository;

    public GetStockByIdQueryHandler(IStockRepository repository)
    {
        _repository = repository;
    }

    public async Task<StockDto?> Handle(GetStockByIdQuery request, CancellationToken cancellationToken)
    {
        var stock = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        return stock is null ? null : StockMapper.ToDto(stock);
    }
}
