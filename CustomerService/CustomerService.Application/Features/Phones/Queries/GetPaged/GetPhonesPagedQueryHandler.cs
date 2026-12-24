using System.Linq;
using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Features.Phones.Dtos;
using CustomerService.Application.Features.Phones.Mappers;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Phones.Queries.GetPaged;

public sealed class GetPhonesPagedQueryHandler : IRequestHandler<GetPhonesPagedQuery, PagedResponse<PhoneDto>>
{
    private readonly ICustomerPhoneRepository _repository;

    public GetPhonesPagedQueryHandler(ICustomerPhoneRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResponse<PhoneDto>> Handle(GetPhonesPagedQuery request, CancellationToken cancellationToken)
    {
        var result = await _repository.GetPagedAsync(request.PageNumber, request.PageSize, cancellationToken).ConfigureAwait(false);
        var mapped = result.Items.Select(PhoneMapper.ToDto).ToArray();
        return new PagedResponse<PhoneDto>(mapped, result.PageNumber, result.PageSize, result.TotalCount);
    }
}
