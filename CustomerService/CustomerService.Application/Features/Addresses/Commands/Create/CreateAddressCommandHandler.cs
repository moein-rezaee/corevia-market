using System;
using CustomerService.Application.Features.Addresses.Dtos;
using CustomerService.Application.Features.Addresses.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Addresses.Commands.Create;

public sealed class CreateAddressCommandHandler : IRequestHandler<CreateAddressCommand, AddressDto>
{
    private readonly ICustomerAddressRepository _repository;

    public CreateAddressCommandHandler(ICustomerAddressRepository repository)
    {
        _repository = repository;
    }

    public async Task<AddressDto> Handle(CreateAddressCommand request, CancellationToken cancellationToken)
    {
        var domain = new CustomerAddress
        {
            Id = Guid.NewGuid().ToString(),
            CustomerId = request.CustomerId?.ToString(),
            Title = request.Title?.Trim() ?? string.Empty,
            CityId = request.CityId?.ToString(),
            Address = request.Address?.Trim() ?? string.Empty,
            PostalCode = request.PostalCode?.Trim(),
            IsMain = request.IsMain,
            Description = request.Description?.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude
        };

        var created = await _repository.CreateAsync(domain, cancellationToken).ConfigureAwait(false);
        return AddressMapper.ToDto(created);
    }
}
