using System;
using CustomerService.Application.Features.Phones.Dtos;
using CustomerService.Application.Features.Phones.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Phones.Commands.Create;

public sealed class CreatePhoneCommandHandler : IRequestHandler<CreatePhoneCommand, PhoneDto>
{
    private readonly ICustomerPhoneRepository _repository;

    public CreatePhoneCommandHandler(ICustomerPhoneRepository repository)
    {
        _repository = repository;
    }

    public async Task<PhoneDto> Handle(CreatePhoneCommand request, CancellationToken cancellationToken)
    {
        var domain = new CustomerPhone
        {
            Id = Guid.NewGuid().ToString(),
            CustomerId = request.CustomerId?.ToString(),
            Number = request.Number,
            IsPrimary = request.IsPrimary,
            Description = request.Description?.Trim(),
            Type = request.Type
        };

        var created = await _repository.CreateAsync(domain, cancellationToken).ConfigureAwait(false);
        return PhoneMapper.ToDto(created);
    }
}
