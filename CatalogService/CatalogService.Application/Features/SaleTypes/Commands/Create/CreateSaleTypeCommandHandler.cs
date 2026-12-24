using CatalogService.Application.Features.SaleTypes.Dtos;
using CatalogService.Application.Features.SaleTypes.Mappers;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.SaleTypes.Commands.Create;

public sealed class CreateSaleTypeCommandHandler(ISaleTypeRepository repository) : IRequestHandler<CreateSaleTypeCommand, SaleTypeDto>
{
    private readonly ISaleTypeRepository _repository = repository;

    public async Task<SaleTypeDto> Handle(CreateSaleTypeCommand request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateAsync(
            new SaleType
            {
                Title = request.Title,
                Market = request.Market,
                IsAvailable = request.IsAvailable
            },
            cancellationToken).ConfigureAwait(false);

        return SaleTypeMapper.ToDto(created);
    }
}
