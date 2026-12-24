using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Units.Commands.Delete;

public sealed class DeleteUnitCommandHandler(IUnitRepository repository) : IRequestHandler<DeleteUnitCommand>
{
    private readonly IUnitRepository _repository = repository;

    public async Task Handle(DeleteUnitCommand request, CancellationToken cancellationToken)
    {
        await _repository.DeleteAsync(request.Id, cancellationToken).ConfigureAwait(false);
    }
}
