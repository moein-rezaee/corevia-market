using CatalogService.Application.Features.Units.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Units.Queries.GetAll;

public sealed record GetUnitsQuery() : IRequest<IReadOnlyCollection<UnitDto>>;
