using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.Provinces.Commands.Delete;

public sealed class DeleteProvinceCommandHandler : IRequestHandler<DeleteProvinceCommand, Unit>
{
    private readonly IProvinceRepository _repository;

    public DeleteProvinceCommandHandler(IProvinceRepository repository)
    {
        _repository = repository;
    }

    public async Task<Unit> Handle(DeleteProvinceCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await _repository.DeleteAsync(request.Id, cancellationToken).ConfigureAwait(false);
            return Unit.Value;
        }
        catch (NotSupportedException ex)
        {
            throw new BadRequestException("Province deletion is not available yet.", "province_deletion_not_supported", innerException: ex);
        }
    }
}
