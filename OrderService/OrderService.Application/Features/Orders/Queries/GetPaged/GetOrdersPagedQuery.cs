using MediatR;
using OrderService.Application.Common.Pagination;
using OrderService.Application.Features.Orders.Dtos;
using OrderService.Domain.Entities;

namespace OrderService.Application.Features.Orders.Queries.GetPaged;

public sealed record GetOrdersPagedQuery(
    string? CustomerId,
    OrderStatus? Status,
    int PageNumber = 1,
    int PageSize = 20,
    bool ForceRefresh = false) : IRequest<PagedResponse<OrderDto>>;
