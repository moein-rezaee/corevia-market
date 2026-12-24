using CatalogService.Application.Features.Units.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Units.Commands.Create;

public sealed record CreateUnitCommand(string Title) : IRequest<UnitDto>;
