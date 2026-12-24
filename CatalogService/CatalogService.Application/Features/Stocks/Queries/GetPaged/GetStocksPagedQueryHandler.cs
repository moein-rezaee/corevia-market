using System.Linq;
using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Features.Stocks.Dtos;
using CatalogService.Application.Features.Stocks.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Stocks.Queries.GetPaged;

public sealed class GetStocksPagedQueryHandler : IRequestHandler<GetStocksPagedQuery, PagedResponse<StockDto>>
{
    private readonly IStockRepository _repository;

    public GetStocksPagedQueryHandler(IStockRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResponse<StockDto>> Handle(GetStocksPagedQuery request, CancellationToken cancellationToken)
    {
        var result = await _repository.GetPagedAsync(request.PageNumber, request.PageSize, cancellationToken).ConfigureAwait(false);
        var mapped = result.Items.Select(StockMapper.ToDto).ToArray();
        return new PagedResponse<StockDto>(mapped, result.PageNumber, result.PageSize, result.TotalCount);
    }
}
