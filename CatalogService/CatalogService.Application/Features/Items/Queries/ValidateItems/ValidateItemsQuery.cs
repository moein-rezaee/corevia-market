using CatalogService.Application.Features.Items.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Items.Queries.ValidateItems;

/// <summary>
/// Query to validate multiple item IDs existence.
/// Returns validation results for each item ID.
/// </summary>
public sealed record ValidateItemsQuery(IReadOnlyCollection<string> ItemIds) : IRequest<IReadOnlyCollection<ItemValidationDto>>;