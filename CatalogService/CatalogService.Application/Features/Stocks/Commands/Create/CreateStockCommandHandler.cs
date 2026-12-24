using CatalogService.Application.Features.Stocks.Dtos;
using CatalogService.Application.Features.Stocks.Mappers;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Stocks.Commands.Create;

public sealed class CreateStockCommandHandler(IStockRepository repository) : IRequestHandler<CreateStockCommand, StockDto>
{
    private readonly IStockRepository _repository = repository;

    public async Task<StockDto> Handle(CreateStockCommand request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateAsync(
            new Stock
            {
                Code = request.Code,
                Title = request.Title,
                IsActive = request.IsActive
            },
            cancellationToken).ConfigureAwait(false);

        return StockMapper.ToDto(created);
    }
}
