using CustomerService.Application.Features.Customers.Dtos;
using CustomerService.Application.Features.Customers.Mappers;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Customers.Queries.GetById;

public sealed class GetCustomerByIdQueryHandler : IRequestHandler<GetCustomerByIdQuery, CustomerDto?>
{
    private readonly ICustomerRepository _repository;

    public GetCustomerByIdQueryHandler(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<CustomerDto?> Handle(GetCustomerByIdQuery request, CancellationToken cancellationToken)
    {
        var id = request.Id.ToString();
        var customer = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return customer is null ? null : CustomerMapper.ToDto(customer);
    }
}
