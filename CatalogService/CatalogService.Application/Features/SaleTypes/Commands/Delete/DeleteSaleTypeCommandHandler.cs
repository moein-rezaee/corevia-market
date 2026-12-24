using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.SaleTypes.Commands.Delete;

public sealed class DeleteSaleTypeCommandHandler(ISaleTypeRepository repository) : IRequestHandler<DeleteSaleTypeCommand>
{
    private readonly ISaleTypeRepository _repository = repository;

    public async Task Handle(DeleteSaleTypeCommand request, CancellationToken cancellationToken)
    {
        await _repository.DeleteAsync(request.Id, cancellationToken).ConfigureAwait(false);
    }
}
