using CustomerService.Application.Features.RealCustomers.Dtos;
using CustomerService.Application.Features.RealCustomers.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.RealCustomers.Queries.GetById;

public sealed class GetRealCustomerByIdQueryHandler : IRequestHandler<GetRealCustomerByIdQuery, RealCustomerDto?>
{
    private readonly ICustomerRepository _repository;

    public GetRealCustomerByIdQueryHandler(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<RealCustomerDto?> Handle(GetRealCustomerByIdQuery request, CancellationToken cancellationToken)
    {
        var customer = await _repository.GetByIdAsync(request.Id.ToString(), cancellationToken).ConfigureAwait(false);
        if (customer is null || customer.CustomerType != CustomerType.RealCustomer)
        {
            return null;
        }

        return RealCustomerMapper.ToDto(customer);
    }
}
