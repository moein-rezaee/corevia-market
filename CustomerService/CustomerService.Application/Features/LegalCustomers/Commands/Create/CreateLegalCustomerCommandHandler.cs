using System;
using System.Linq;
using CustomerService.Application.Features.LegalCustomers.Dtos;
using CustomerService.Application.Features.LegalCustomers.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.LegalCustomers.Commands.Create;

public sealed class CreateLegalCustomerCommandHandler : IRequestHandler<CreateLegalCustomerCommand, LegalCustomerDto>
{
    private readonly ICustomerRepository _repository;

    public CreateLegalCustomerCommandHandler(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<LegalCustomerDto> Handle(CreateLegalCustomerCommand request, CancellationToken cancellationToken)
    {
        var economicCode = request.EconomicCode?.Trim();
        if (!string.IsNullOrWhiteSpace(economicCode))
        {
            var allCustomers = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var duplicate = allCustomers.Any(customer =>
                customer.CustomerType == CustomerType.LegalCustomer &&
                string.Equals(customer.EconomicCode?.Trim(), economicCode, StringComparison.OrdinalIgnoreCase));

            if (duplicate)
            {
                throw new BadRequestException(
                    $"A legal customer with EconomicCode '{economicCode}' already exists.",
                    "duplicate_legal_customer_economic_code");
            }
        }

        var trimmedCompanyName = request.CompanyName.Trim();
        if (string.IsNullOrWhiteSpace(trimmedCompanyName))
        {
            throw new BadRequestException("Company name is required for legal customers.", "invalid_legal_customer_company_name");
        }

        var categoryIds = request.CategoryId.HasValue
            ? new[] { request.CategoryId.Value.ToString() }
            : Array.Empty<string>();

        var domainCustomer = new Customer
        {
            Guid = Guid.NewGuid().ToString(),
            FirstName = trimmedCompanyName,
            CompanyName = trimmedCompanyName,
            CustomerType = CustomerType.LegalCustomer,
            EconomicCode = economicCode,
            Email = request.Email,
            Addresses = Array.Empty<CustomerAddress>(),
            Phones = Array.Empty<CustomerPhone>(),
            CategoryIds = categoryIds
        };

        var created = await _repository.CreateAsync(domainCustomer, cancellationToken).ConfigureAwait(false);
        return LegalCustomerMapper.ToDto(created);
    }
}
