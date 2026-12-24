using CustomerService.Application.Features.Addresses.Dtos;
using CustomerService.Application.Features.Addresses.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Addresses.Commands.Update;

public sealed class UpdateAddressCommandHandler : IRequestHandler<UpdateAddressCommand, AddressDto>
{
    private readonly ICustomerAddressRepository _repository;

    public UpdateAddressCommandHandler(ICustomerAddressRepository repository)
    {
        _repository = repository;
    }

    public async Task<AddressDto> Handle(UpdateAddressCommand request, CancellationToken cancellationToken)
    {
        var domain = new CustomerAddress
        {
            Id = request.Id.ToString(),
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

        var updated = await _repository.UpdateAsync(request.Id, domain, cancellationToken).ConfigureAwait(false);
        return AddressMapper.ToDto(updated);
    }
}
