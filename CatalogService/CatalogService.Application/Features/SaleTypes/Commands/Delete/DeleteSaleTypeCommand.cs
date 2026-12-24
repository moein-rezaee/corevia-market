using MediatR;

namespace CatalogService.Application.Features.SaleTypes.Commands.Delete;

public sealed record DeleteSaleTypeCommand(string Id) : IRequest;
