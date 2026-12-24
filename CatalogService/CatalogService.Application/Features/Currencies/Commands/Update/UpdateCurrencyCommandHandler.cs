using CatalogService.Application.Features.Currencies.Dtos;
using CatalogService.Application.Features.Currencies.Mappers;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Currencies.Commands.Update;

public sealed class UpdateCurrencyCommandHandler(ICurrencyRepository repository) : IRequestHandler<UpdateCurrencyCommand, CurrencyDto>
{
    private readonly ICurrencyRepository _repository = repository;

    public async Task<CurrencyDto> Handle(UpdateCurrencyCommand request, CancellationToken cancellationToken)
    {
        var updated = await _repository.UpdateAsync(
            request.Id,
            new Currency
            {
                Title = request.Title,
                IsMain = request.IsMain,
                PrecisionCount = request.PrecisionCount
            },
            cancellationToken).ConfigureAwait(false);

        return CurrencyMapper.ToDto(updated);
    }
}
