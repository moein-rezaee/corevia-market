using CatalogService.Application.Common.Exceptions;
using MediatR;

namespace CatalogService.Application.Features.Items.Commands.Delete;

public sealed class DeleteItemCommandHandler : IRequestHandler<DeleteItemCommand>
{
    public Task Handle(DeleteItemCommand request, CancellationToken cancellationToken)
    {
        throw new NotImplementedFeatureException("Item deletion is not supported yet.");
    }
}
