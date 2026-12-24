using CatalogService.Application.Features.Currencies.Dtos;
using CatalogService.Application.Features.Currencies.Mappers;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Currencies.Commands.Create;

public sealed class CreateCurrencyCommandHandler(ICurrencyRepository repository) : IRequestHandler<CreateCurrencyCommand, CurrencyDto>
{
    private readonly ICurrencyRepository _repository = repository;

    public async Task<CurrencyDto> Handle(CreateCurrencyCommand request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateAsync(
            new Currency
            {
                Title = request.Title,
                IsMain = request.IsMain,
                PrecisionCount = request.PrecisionCount
            },
            cancellationToken).ConfigureAwait(false);

        return CurrencyMapper.ToDto(created);
    }
}
