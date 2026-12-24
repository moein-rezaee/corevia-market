using CatalogService.Application.Features.Units.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Units.Queries.GetById;

public sealed record GetUnitByIdQuery(string Id) : IRequest<UnitDto?>;
