using System.Linq;
using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Features.Currencies.Dtos;
using CatalogService.Application.Features.Currencies.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Currencies.Queries.GetPaged;

public sealed class GetCurrenciesPagedQueryHandler : IRequestHandler<GetCurrenciesPagedQuery, PagedResponse<CurrencyDto>>
{
    private readonly ICurrencyRepository _repository;

    public GetCurrenciesPagedQueryHandler(ICurrencyRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResponse<CurrencyDto>> Handle(GetCurrenciesPagedQuery request, CancellationToken cancellationToken)
    {
        var result = await _repository.GetPagedAsync(request.PageNumber, request.PageSize, cancellationToken).ConfigureAwait(false);
        var mapped = result.Items.Select(CurrencyMapper.ToDto).ToArray();
        return new PagedResponse<CurrencyDto>(mapped, result.PageNumber, result.PageSize, result.TotalCount);
    }
}
