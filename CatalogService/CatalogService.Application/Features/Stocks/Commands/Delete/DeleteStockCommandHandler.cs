using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Stocks.Commands.Delete;

public sealed class DeleteStockCommandHandler(IStockRepository repository) : IRequestHandler<DeleteStockCommand>
{
    private readonly IStockRepository _repository = repository;

    public async Task Handle(DeleteStockCommand request, CancellationToken cancellationToken)
    {
        await _repository.DeleteAsync(request.Id, cancellationToken).ConfigureAwait(false);
    }
}
