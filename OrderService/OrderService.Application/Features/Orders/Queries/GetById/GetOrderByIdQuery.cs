using MediatR;
using OrderService.Application.Features.Orders.Dtos;

namespace OrderService.Application.Features.Orders.Queries.GetById;

public sealed record GetOrderByIdQuery(string Id) : IRequest<OrderDto?>;
