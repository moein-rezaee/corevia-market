using CatalogService.Application.Features.Stocks.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Stocks.Commands.Update;

public sealed record UpdateStockCommand(string Id, int Code, string Title, bool IsActive) : IRequest<StockDto>;
