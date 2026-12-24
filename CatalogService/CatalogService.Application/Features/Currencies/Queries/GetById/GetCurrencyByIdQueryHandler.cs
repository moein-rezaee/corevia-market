using CatalogService.Application.Features.Currencies.Dtos;
using CatalogService.Application.Features.Currencies.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Currencies.Queries.GetById;

public sealed class GetCurrencyByIdQueryHandler : IRequestHandler<GetCurrencyByIdQuery, CurrencyDto?>
{
    private readonly ICurrencyRepository _repository;

    public GetCurrencyByIdQueryHandler(ICurrencyRepository repository)
    {
        _repository = repository;
    }

    public async Task<CurrencyDto?> Handle(GetCurrencyByIdQuery request, CancellationToken cancellationToken)
    {
        var currency = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        return currency is null ? null : CurrencyMapper.ToDto(currency);
    }
}
