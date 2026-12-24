using System.Linq;
using CatalogService.Application.Features.Stocks.Dtos;
using CatalogService.Application.Features.Stocks.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Stocks.Queries.GetAll;

public sealed class GetStocksQueryHandler : IRequestHandler<GetStocksQuery, IReadOnlyCollection<StockDto>>
{
    private readonly IStockRepository _repository;

    public GetStocksQueryHandler(IStockRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<StockDto>> Handle(GetStocksQuery request, CancellationToken cancellationToken)
    {
        var stocks = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return stocks.Select(StockMapper.ToDto).ToArray();
    }
}
