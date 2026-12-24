using MediatR;

namespace CustomerService.Application.Features.Addresses.Queries.ValidateOwnership;

public sealed record ValidateAddressOwnershipQuery(string UserId, Guid AddressId) : IRequest<bool>;
