using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.RealCustomers.Commands.Delete;

public sealed class DeleteRealCustomerCommandHandler : IRequestHandler<DeleteRealCustomerCommand, Unit>
{
    private readonly ICustomerRepository _repository;

    public DeleteRealCustomerCommandHandler(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<Unit> Handle(DeleteRealCustomerCommand request, CancellationToken cancellationToken)
    {
        var id = request.Id.ToString();
        var existing = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new NotFoundException($"Customer '{request.Id}' not found.");
        }

        if (existing.CustomerType != CustomerType.RealCustomer)
        {
            throw new BadRequestException(
                $"Customer '{request.Id}' is not a real customer.",
                "customer_type_mismatch");
        }

        await _repository.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}
