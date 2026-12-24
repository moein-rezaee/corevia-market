using System.Linq;
using CatalogService.Application.Features.Currencies.Dtos;
using CatalogService.Application.Features.Currencies.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Currencies.Queries.GetAll;

public sealed class GetCurrenciesQueryHandler : IRequestHandler<GetCurrenciesQuery, IReadOnlyCollection<CurrencyDto>>
{
    private readonly ICurrencyRepository _repository;

    public GetCurrenciesQueryHandler(ICurrencyRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<CurrencyDto>> Handle(GetCurrenciesQuery request, CancellationToken cancellationToken)
    {
        var currencies = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return currencies.Select(CurrencyMapper.ToDto).ToArray();
    }
}
