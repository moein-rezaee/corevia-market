using CatalogService.Application.Features.SaleTypes.Dtos;
using CatalogService.Application.Features.SaleTypes.Mappers;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.SaleTypes.Commands.Update;

public sealed class UpdateSaleTypeCommandHandler(ISaleTypeRepository repository) : IRequestHandler<UpdateSaleTypeCommand, SaleTypeDto>
{
    private readonly ISaleTypeRepository _repository = repository;

    public async Task<SaleTypeDto> Handle(UpdateSaleTypeCommand request, CancellationToken cancellationToken)
    {
        var updated = await _repository.UpdateAsync(
            request.Id,
            new SaleType
            {
                Title = request.Title,
                Market = request.Market,
                IsAvailable = request.IsAvailable
            },
            cancellationToken).ConfigureAwait(false);

        return SaleTypeMapper.ToDto(updated);
    }
}
