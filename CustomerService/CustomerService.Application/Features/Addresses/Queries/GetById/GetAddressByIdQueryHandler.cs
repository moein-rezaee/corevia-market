using CustomerService.Application.Features.Addresses.Dtos;
using CustomerService.Application.Features.Addresses.Mappers;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Addresses.Queries.GetById;

public sealed class GetAddressByIdQueryHandler : IRequestHandler<GetAddressByIdQuery, AddressDto?>
{
    private readonly ICustomerAddressRepository _repository;
    public GetAddressByIdQueryHandler(ICustomerAddressRepository repository)
    {
        _repository = repository;
    }

    public async Task<AddressDto?> Handle(GetAddressByIdQuery request, CancellationToken cancellationToken)
    {
        // find by Id (Guid)
        var all = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var idStr = request.Id.ToString();
        var address = all.FirstOrDefault(a => string.Equals(a.Id, idStr, StringComparison.OrdinalIgnoreCase));
        if (address is null) return null;

        var dto = AddressMapper.ToDto(address);

        return dto;
    }
}
