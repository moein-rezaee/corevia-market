using CustomerService.Application.Features.Customers.Dtos;
using CustomerService.Application.Features.Customers.Mappers;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Customers.Queries.GetByPhone;

public sealed class GetCustomerByPhoneQueryHandler : IRequestHandler<GetCustomerByPhoneQuery, CustomerDto?>
{
    private readonly ICustomerRepository _repository;

    public GetCustomerByPhoneQueryHandler(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<CustomerDto?> Handle(GetCustomerByPhoneQuery request, CancellationToken cancellationToken)
    {
        var normalizedPhone = NormalizePhone(request.PhoneNumber);
        var customer = await _repository.GetByPhoneAsync(normalizedPhone, cancellationToken, request.Fresh).ConfigureAwait(false);
        return customer is null ? null : CustomerMapper.ToDto(customer);
    }

    private static string NormalizePhone(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var buffer = new char[value.Length];
        var count = 0;
        foreach (var ch in value)
        {
            if (!char.IsDigit(ch))
            {
                continue;
            }

            buffer[count++] = ch switch
            {
                >= '\u06F0' and <= '\u06F9' => (char)('0' + (ch - '\u06F0')),
                >= '\u0660' and <= '\u0669' => (char)('0' + (ch - '\u0660')),
                _ => ch
            };
        }

        return new string(buffer, 0, count);
    }
}
