using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Currencies.Commands.Delete;

public sealed class DeleteCurrencyCommandHandler(ICurrencyRepository repository) : IRequestHandler<DeleteCurrencyCommand>
{
    private readonly ICurrencyRepository _repository = repository;

    public async Task Handle(DeleteCurrencyCommand request, CancellationToken cancellationToken)
    {
        await _repository.DeleteAsync(request.Id, cancellationToken).ConfigureAwait(false);
    }
}
