using CatalogService.Application.Features.Stocks.Dtos;
using CatalogService.Application.Features.Stocks.Mappers;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Stocks.Commands.Update;

public sealed class UpdateStockCommandHandler(IStockRepository repository) : IRequestHandler<UpdateStockCommand, StockDto>
{
    private readonly IStockRepository _repository = repository;

    public async Task<StockDto> Handle(UpdateStockCommand request, CancellationToken cancellationToken)
    {
        var updated = await _repository.UpdateAsync(
            request.Id,
            new Stock
            {
                Code = request.Code,
                Title = request.Title,
                IsActive = request.IsActive
            },
            cancellationToken).ConfigureAwait(false);

        return StockMapper.ToDto(updated);
    }
}
