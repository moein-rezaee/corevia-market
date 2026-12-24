using ErrorHandling.Core.Exceptions;
using EventBus.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Ports;

namespace OrderService.Application.Features.Orders.Commands.UnClose;

public sealed class UnCloseOrderCommandHandler(IOrderRepository orderRepository,
    IEventBus eventBus, ILogger<UnCloseOrderCommandHandler> logger)
    : IRequestHandler<UnCloseOrderCommand, Unit>
{
    private readonly IOrderRepository _orderRepository = orderRepository;
    private readonly IEventBus _eventBus = eventBus;
    private readonly ILogger<UnCloseOrderCommandHandler> _logger = logger;

    public async Task<Unit> Handle(UnCloseOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetAsync(request.Id, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Order '{request.Id}' not found.", "OrderNotFound");

        await _orderRepository.UnCloseAsync(order, cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}
