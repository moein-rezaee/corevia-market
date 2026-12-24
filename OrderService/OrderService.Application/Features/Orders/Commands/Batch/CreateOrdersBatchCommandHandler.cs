using ErrorHandling.Core.Exceptions;
using MediatR;

namespace OrderService.Application.Features.Orders.Commands.Batch;

public sealed class CreateOrdersBatchCommandHandler : IRequestHandler<CreateOrdersBatchCommand, Unit>
{
    public Task<Unit> Handle(CreateOrdersBatchCommand request, CancellationToken cancellationToken)
    {
        throw new NotImplementedFeatureException("Creating orders in batch is not implemented yet.");
    }
}

