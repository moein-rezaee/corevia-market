using System;
using System.Linq;
using CustomerService.Application.Features.LegalCustomers.Dtos;
using CustomerService.Application.Features.LegalCustomers.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.LegalCustomers.Commands.Update;

public sealed class UpdateLegalCustomerCommandHandler : IRequestHandler<UpdateLegalCustomerCommand, LegalCustomerDto>
{
    private readonly ICustomerRepository _repository;

    public UpdateLegalCustomerCommandHandler(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<LegalCustomerDto> Handle(UpdateLegalCustomerCommand request, CancellationToken cancellationToken)
    {
        var id = request.Id.ToString();
        var existing = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new NotFoundException($"Customer '{request.Id}' not found.");
        }

        var economicCode = request.EconomicCode?.Trim();
        if (!string.IsNullOrWhiteSpace(economicCode))
        {
            var allCustomers = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var duplicate = allCustomers.Any(customer =>
                customer.CustomerType == CustomerType.LegalCustomer &&
                string.Equals(customer.EconomicCode?.Trim(), economicCode, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(customer.Id, id, StringComparison.OrdinalIgnoreCase));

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

        var updatedCustomer = new Customer
        {
            Id = id,
            Guid = existing.Guid,
            FirstName = trimmedCompanyName,
            Title = existing.Title,
            CompanyName = trimmedCompanyName,
            PhoneNumber = existing.PhoneNumber,
            CustomerType = CustomerType.LegalCustomer,
            EconomicCode = economicCode,
            NationalId = existing.NationalId,
            Email = request.Email,
            Version = existing.Version,
            Addresses = existing.Addresses,
            Phones = existing.Phones,
            CategoryIds = categoryIds
        };

        var saved = await _repository.UpdateAsync(id, updatedCustomer, cancellationToken).ConfigureAwait(false);
        return LegalCustomerMapper.ToDto(saved);
    }
}
