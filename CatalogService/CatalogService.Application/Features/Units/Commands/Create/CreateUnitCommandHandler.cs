using CatalogService.Application.Features.Units.Dtos;
using CatalogService.Application.Features.Units.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Units.Commands.Create;

public sealed class CreateUnitCommandHandler(IUnitRepository repository) : IRequestHandler<CreateUnitCommand, UnitDto>
{
    private readonly IUnitRepository _repository = repository;

    public async Task<UnitDto> Handle(CreateUnitCommand request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateAsync(
            new Domain.Entities.Unit { Title = request.Title },
            cancellationToken).ConfigureAwait(false);

        return UnitMapper.ToDto(created);
    }
}
