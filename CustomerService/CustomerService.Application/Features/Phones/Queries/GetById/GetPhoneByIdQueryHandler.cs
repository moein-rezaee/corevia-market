using CustomerService.Application.Features.Phones.Dtos;
using CustomerService.Application.Features.Phones.Mappers;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Phones.Queries.GetById;

public sealed class GetPhoneByIdQueryHandler : IRequestHandler<GetPhoneByIdQuery, PhoneDto?>
{
    private readonly ICustomerPhoneRepository _repository;

    public GetPhoneByIdQueryHandler(ICustomerPhoneRepository repository)
    {
        _repository = repository;
    }

    public async Task<PhoneDto?> Handle(GetPhoneByIdQuery request, CancellationToken cancellationToken)
    {
        var phone = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        return phone is null ? null : PhoneMapper.ToDto(phone);
    }
}
