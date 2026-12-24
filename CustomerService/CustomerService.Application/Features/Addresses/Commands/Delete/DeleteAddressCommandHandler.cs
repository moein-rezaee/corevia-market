using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.Addresses.Commands.Delete;

public sealed class DeleteAddressCommandHandler : IRequestHandler<DeleteAddressCommand, Unit>
{
    private readonly ICustomerAddressRepository _repository;

    public DeleteAddressCommandHandler(ICustomerAddressRepository repository)
    {
        _repository = repository;
    }

    public async Task<Unit> Handle(DeleteAddressCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var all = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var idStr = request.Id.ToString();
            var existing = all.FirstOrDefault(a => string.Equals(a.Id, idStr, StringComparison.OrdinalIgnoreCase));
            if (existing is null)
                throw new NotFoundException($"Address '{request.Id}' not found.");

            await _repository.DeleteAsync(request.Id, cancellationToken).ConfigureAwait(false);
            return Unit.Value;
        }
        catch (NotSupportedException ex)
        {
            throw new BadRequestException("Address deletion is not available yet.", "address_deletion_not_supported", innerException: ex);
        }
    }
}
