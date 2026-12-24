using MediatR;
using OrderService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using EventBus.Abstractions;
using Microsoft.Extensions.Logging;

namespace OrderService.Application.Features.Orders.Commands.Close;

public sealed class CloseOrderCommandHandler(IOrderRepository orderProvider,
    IEventBus eventBus, ILogger<CloseOrderCommandHandler> logger)
    : IRequestHandler<CloseOrderCommand, Unit>
{
    private readonly IOrderRepository _orderProvider = orderProvider;
    private readonly IEventBus _eventBus = eventBus;
    private readonly ILogger<CloseOrderCommandHandler> _logger = logger;

    public async Task<Unit> Handle(CloseOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderProvider.GetAsync(request.Id, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Order '{request.Id}' not found.", "OrderNotFound");

        await _orderProvider.CloseAsync(order, cancellationToken).ConfigureAwait(false);

        return Unit.Value;
    }
}
