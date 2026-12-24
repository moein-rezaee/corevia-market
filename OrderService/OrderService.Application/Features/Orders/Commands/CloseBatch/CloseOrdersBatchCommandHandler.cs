using ErrorHandling.Core.Exceptions;
using EventBus.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Ports;

namespace OrderService.Application.Features.Orders.Commands.CloseBatch;

public sealed class CloseOrdersBatchCommandHandler(IOrderRepository orderRepository,
    IEventBus eventBus, ILogger<CloseOrdersBatchCommandHandler> logger)
    : IRequestHandler<CloseOrdersBatchCommand, Unit>
{
    private readonly IOrderRepository _orderRepository = orderRepository;
    private readonly IEventBus _eventBus = eventBus;
    private readonly ILogger<CloseOrdersBatchCommandHandler> _logger = logger;

    public async Task<Unit> Handle(CloseOrdersBatchCommand request, CancellationToken cancellationToken)
    {
        if (request.Ids is null || request.Ids.Count == 0)
        {
            throw new BadRequestException("At least one order ID must be provided.", "EmptyOrderIds");
        }

        var orders = new List<Domain.Entities.Order>();
        foreach (var id in request.Ids)
        {
            var order = await _orderRepository.GetAsync(id.ToString(), cancellationToken).ConfigureAwait(false);
            if (order is null)
            {
                throw new NotFoundException($"Order '{id}' not found.", "OrderNotFound");
            }
            orders.Add(order);
        }

        await _orderRepository.CloseBatchAsync(orders, cancellationToken).ConfigureAwait(false);

        return Unit.Value;
    }
}
