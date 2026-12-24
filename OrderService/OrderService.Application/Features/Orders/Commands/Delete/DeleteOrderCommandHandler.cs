using MediatR;
using ErrorHandling.Core.Exceptions;

namespace OrderService.Application.Features.Orders.Commands.Delete;

public sealed class DeleteOrderCommandHandler : IRequestHandler<DeleteOrderCommand, Unit>
{
    public Task<Unit> Handle(DeleteOrderCommand request, CancellationToken cancellationToken)
    {

        //TODO : complete delete method according sepidarRest and sepidar info after delete complete publish delete event
        throw new NotImplementedFeatureException("Deleting orders is not implemented for the current provider.");
    }
}
