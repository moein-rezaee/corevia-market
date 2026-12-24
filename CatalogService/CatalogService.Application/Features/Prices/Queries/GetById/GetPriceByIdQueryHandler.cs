using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Application.Features.Prices.Dtos;
using CatalogService.Application.Features.Prices.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Prices.Queries.GetById;

public sealed class GetPriceByIdQueryHandler : IRequestHandler<GetPriceByIdQuery, PriceDto?>
{
    private readonly IPriceRepository _repository;
    private readonly ISaleTypeRepository _saleTypeRepository;
    private readonly IItemRepository _itemRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IUnitRepository _unitRepository;

    public GetPriceByIdQueryHandler(
        IPriceRepository repository,
        ISaleTypeRepository saleTypeRepository,
        IItemRepository itemRepository,
        ICurrencyRepository currencyRepository,
        IUnitRepository unitRepository)
    {
        _repository = repository;
        _saleTypeRepository = saleTypeRepository;
        _itemRepository = itemRepository;
        _currencyRepository = currencyRepository;
        _unitRepository = unitRepository;
    }

    public async Task<PriceDto?> Handle(GetPriceByIdQuery request, CancellationToken cancellationToken)
    {
        var price = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (price is null) return null;

        var saleTypes = (await _saleTypeRepository.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Id, x => x);
        var items = (await _itemRepository.GetAllAsync(stockId: null, applyCurrentFiscalYear: false, cancellationToken: cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Id, x => x);
        var currencies = (await _currencyRepository.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Id, x => x);
        var units = (await _unitRepository.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Id, x => x);

        return PriceMapper.ToDto(price, saleTypes, items, currencies, units);
    }
}
