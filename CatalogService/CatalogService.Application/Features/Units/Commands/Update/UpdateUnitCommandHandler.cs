using CatalogService.Application.Features.Units.Dtos;
using CatalogService.Application.Features.Units.Mappers;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Units.Commands.Update;

public sealed class UpdateUnitCommandHandler(IUnitRepository repository) : IRequestHandler<UpdateUnitCommand, UnitDto>
{
    private readonly IUnitRepository _repository = repository;

    public async Task<UnitDto> Handle(UpdateUnitCommand request, CancellationToken cancellationToken)
    {
        var updated = await _repository.UpdateAsync(
            request.Id,
            new Domain.Entities.Unit { Title = request.Title },
            cancellationToken).ConfigureAwait(false);

        return UnitMapper.ToDto(updated);
    }
}
