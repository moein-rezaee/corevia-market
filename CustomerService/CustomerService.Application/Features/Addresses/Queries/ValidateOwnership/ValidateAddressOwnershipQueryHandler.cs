using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Addresses.Queries.ValidateOwnership;

public sealed class ValidateAddressOwnershipQueryHandler : IRequestHandler<ValidateAddressOwnershipQuery, bool>
{
    private readonly ICustomerAddressRepository _addressRepository;

    public ValidateAddressOwnershipQueryHandler(ICustomerAddressRepository addressRepository)
    {
        _addressRepository = addressRepository;
    }

    public async Task<bool> Handle(ValidateAddressOwnershipQuery request, CancellationToken cancellationToken)
    {
        var address = await _addressRepository.GetByIdAsync(request.AddressId, cancellationToken).ConfigureAwait(false);
        
        if (address is null)
        {
            return false;
        }

        // Check if address belongs to the user
        return address.CustomerId.ToString() == request.UserId;
    }
}
