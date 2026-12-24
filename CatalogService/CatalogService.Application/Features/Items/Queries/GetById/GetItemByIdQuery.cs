using CatalogService.Application.Features.Items.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Items.Queries.GetById;

public sealed record GetItemByIdQuery(string Id) : IRequest<ItemDto?>;
