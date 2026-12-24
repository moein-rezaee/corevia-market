using System.Threading;
using System.Threading.Tasks;
using CatalogService.Application.Features.Items.Dtos;
using CatalogService.Application.Features.Items.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Items.Queries.GetById;

public sealed class GetItemByIdQueryHandler(IItemRepository repository, IUnitRepository unitRepository) : IRequestHandler<GetItemByIdQuery, ItemDto?>
{
    private readonly IItemRepository _repository = repository;
    private readonly IUnitRepository _unitRepository = unitRepository;

    public async Task<ItemDto?> Handle(GetItemByIdQuery request, CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(request.Id, stockId: null, applyCurrentFiscalYear: false, cancellationToken: cancellationToken).ConfigureAwait(false);

        if (item is null) return null;

        var units = await _unitRepository.GetAllAsync(cancellationToken).ConfigureAwait
        (false);

        var unitsById = units.ToDictionary(u => u.Id, u => u);

        return ItemMapper.ToDto(item, unitsById);
    }
}
