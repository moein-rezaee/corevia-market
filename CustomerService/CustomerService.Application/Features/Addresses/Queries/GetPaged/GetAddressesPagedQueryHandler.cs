using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Features.Addresses.Dtos;
using CustomerService.Application.Features.Addresses.Mappers;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Addresses.Queries.GetPaged;

public sealed class GetAddressesPagedQueryHandler : IRequestHandler<GetAddressesPagedQuery, PagedResponse<AddressDto>>
{
    private readonly ICustomerAddressRepository _repository;
    public GetAddressesPagedQueryHandler(ICustomerAddressRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResponse<AddressDto>> Handle(GetAddressesPagedQuery request, CancellationToken cancellationToken)
    {
        var result = await _repository.GetPagedAsync(request.PageNumber, request.PageSize, cancellationToken).ConfigureAwait(false);
        var mapped = result.Items.Select(AddressMapper.ToDto).ToArray();
        return new PagedResponse<AddressDto>(mapped, result.PageNumber, result.PageSize, result.TotalCount);
    }
}
