using CatalogService.Application.Features.Units.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Units.Commands.Update;

public sealed record UpdateUnitCommand(string Id, string Title) : IRequest<UnitDto>;
