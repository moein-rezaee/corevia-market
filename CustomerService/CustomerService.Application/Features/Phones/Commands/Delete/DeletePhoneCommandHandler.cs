using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.Phones.Commands.Delete;

public sealed class DeletePhoneCommandHandler : IRequestHandler<DeletePhoneCommand, Unit>
{
    private readonly ICustomerPhoneRepository _repository;

    public DeletePhoneCommandHandler(ICustomerPhoneRepository repository)
    {
        _repository = repository;
    }

    public async Task<Unit> Handle(DeletePhoneCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await _repository.DeleteAsync(request.Id, cancellationToken).ConfigureAwait(false);
            return Unit.Value;
        }
        catch (NotSupportedException ex)
        {
            throw new BadRequestException("Phone deletion is not available yet.", "phone_deletion_not_supported", innerException: ex);
        }
    }
}
