using MediatR;

namespace CatalogService.Application.Features.Units.Commands.Delete;

public sealed record DeleteUnitCommand(string Id) : IRequest;
