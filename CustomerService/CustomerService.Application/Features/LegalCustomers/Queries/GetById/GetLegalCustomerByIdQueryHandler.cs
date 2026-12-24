using CustomerService.Application.Features.LegalCustomers.Dtos;
using CustomerService.Application.Features.LegalCustomers.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.LegalCustomers.Queries.GetById;

public sealed class GetLegalCustomerByIdQueryHandler : IRequestHandler<GetLegalCustomerByIdQuery, LegalCustomerDto?>
{
    private readonly ICustomerRepository _repository;

    public GetLegalCustomerByIdQueryHandler(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<LegalCustomerDto?> Handle(GetLegalCustomerByIdQuery request, CancellationToken cancellationToken)
    {
        var customer = await _repository.GetByIdAsync(request.Id.ToString(), cancellationToken).ConfigureAwait(false);
        if (customer is null || customer.CustomerType != CustomerType.LegalCustomer)
        {
            return null;
        }

        return LegalCustomerMapper.ToDto(customer);
    }
}
