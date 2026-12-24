using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.Countries.Commands.Delete;

public sealed class DeleteCountryCommandHandler : IRequestHandler<DeleteCountryCommand, Unit>
{
    private readonly ICountryRepository _repository;

    public DeleteCountryCommandHandler(ICountryRepository repository)
    {
        _repository = repository;
    }

    public async Task<Unit> Handle(DeleteCountryCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await _repository.DeleteAsync(request.Id, cancellationToken).ConfigureAwait(false);
            return Unit.Value;
        }
        catch (NotSupportedException ex)
        {
            throw new BadRequestException("Country deletion is not available yet.", "country_deletion_not_supported", innerException: ex);
        }
    }
}
