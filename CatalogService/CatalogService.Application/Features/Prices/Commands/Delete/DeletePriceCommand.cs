using MediatR;

namespace CatalogService.Application.Features.Prices.Commands.Delete;

public sealed record DeletePriceCommand(string Id) : IRequest;
