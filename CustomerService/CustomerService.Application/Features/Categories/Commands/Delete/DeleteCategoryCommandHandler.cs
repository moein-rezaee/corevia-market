using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Categories.Commands.Delete;

public sealed class DeleteCategoryCommandHandler : IRequestHandler<DeleteCategoryCommand, Unit>
{
    private readonly ICustomerCategoryRepository _repository;

    public DeleteCategoryCommandHandler(ICustomerCategoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<Unit> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        await _repository.DeleteAsync(request.Id, cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}
