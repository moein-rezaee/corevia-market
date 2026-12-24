using CustomerService.Application.Features.Phones.Dtos;
using CustomerService.Application.Features.Phones.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.Phones.Commands.Update;

public sealed class UpdatePhoneCommandHandler : IRequestHandler<UpdatePhoneCommand, PhoneDto>
{
    private readonly ICustomerPhoneRepository _repository;

    public UpdatePhoneCommandHandler(ICustomerPhoneRepository repository)
    {
        _repository = repository;
    }

    public async Task<PhoneDto> Handle(UpdatePhoneCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new NotFoundException($"Phone '{request.Id}' not found.");
        }

        var domain = new CustomerPhone
        {
            Id = existing.Id,
            CustomerId = request.CustomerId?.ToString() ?? existing.CustomerId,
            Number = request.Number,
            IsPrimary = request.IsPrimary,
            Description = request.Description?.Trim(),
            Type = request.Type
        };

        var updated = await _repository.UpdateAsync(request.Id, domain, cancellationToken).ConfigureAwait(false);
        return PhoneMapper.ToDto(updated);
    }
}
