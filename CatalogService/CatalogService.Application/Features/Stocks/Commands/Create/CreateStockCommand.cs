using CatalogService.Application.Features.Stocks.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Stocks.Commands.Create;

public sealed record CreateStockCommand(int Code, string Title, bool IsActive) : IRequest<StockDto>;
