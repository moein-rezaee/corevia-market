using BasketService.Application.Common.Pagination;
using BasketService.Application.Features.Baskets.Dtos;
using MediatR;

namespace BasketService.Application.Features.Baskets.Queries.GetPaged;

public sealed record GetBasketsPagedQuery(int PageNumber = 1, int PageSize = 20) : IRequest<PagedResponse<BasketDto>>;

