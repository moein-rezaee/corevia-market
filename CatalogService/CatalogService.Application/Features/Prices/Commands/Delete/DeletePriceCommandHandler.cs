using System.Threading;
using System.Threading.Tasks;
using CatalogService.Application.Common.Exceptions;
using MediatR;

namespace CatalogService.Application.Features.Prices.Commands.Delete;

public sealed class DeletePriceCommandHandler : IRequestHandler<DeletePriceCommand>
{
    public Task Handle(DeletePriceCommand request, CancellationToken cancellationToken)
    {
        throw new NotImplementedFeatureException("Price deletion is not supported yet.");
    }
}
