using MediatR;

namespace CatalogService.Application.Features.Stocks.Commands.Delete;

public sealed record DeleteStockCommand(string Id) : IRequest;
