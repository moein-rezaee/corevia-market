using ErrorHandling.Core.Exceptions;
using EventBus.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Ports;

namespace OrderService.Application.Features.Orders.Commands.UnCloseBatch;

public sealed class UnCloseOrdersBatchCommandHandler(IOrderRepository orderRepository,
IEventBus eventBus, ILogger<UnCloseOrdersBatchCommandHandler> logger)
: IRequestHandler<UnCloseOrdersBatchCommand, Unit>
{
    private readonly IOrderRepository _orderRepository = orderRepository;
    private readonly IEventBus _eventBus = eventBus;
    private readonly ILogger<UnCloseOrdersBatchCommandHandler> _logger = logger;

    public async Task<Unit> Handle(UnCloseOrdersBatchCommand request, CancellationToken cancellationToken)
    {
        if (request.Ids is null || request.Ids.Count == 0)
        {
            throw new BadRequestException("At least one order ID must be provided.", "EmptyOrderIds");
        }

        var orders = new List<Domain.Entities.Order>();
        foreach (var id in request.Ids)
        {
            var order = await _orderRepository.GetAsync(id.ToString(), cancellationToken).ConfigureAwait(false)
                ?? throw new NotFoundException($"Order '{id}' not found.", "OrderNotFound");

            orders.Add(order);
        }

        await _orderRepository.UnCloseBatchAsync(orders, cancellationToken).ConfigureAwait(false);

        return Unit.Value;
    }
}
