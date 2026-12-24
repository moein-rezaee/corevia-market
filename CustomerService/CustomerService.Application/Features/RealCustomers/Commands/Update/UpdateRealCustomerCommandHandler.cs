using System;
using System.Linq;
using CustomerService.Application.Features.RealCustomers.Dtos;
using CustomerService.Application.Features.RealCustomers.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.RealCustomers.Commands.Update;

public sealed class UpdateRealCustomerCommandHandler : IRequestHandler<UpdateRealCustomerCommand, RealCustomerDto>
{
    private readonly ICustomerRepository _repository;

    public UpdateRealCustomerCommandHandler(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<RealCustomerDto> Handle(UpdateRealCustomerCommand request, CancellationToken cancellationToken)
    {
        var id = request.Id.ToString();
        var existing = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new NotFoundException($"Customer '{request.Id}' not found.");
        }

        var nationalId = request.NationalId?.Trim();
        if (!string.IsNullOrWhiteSpace(nationalId))
        {
            var allCustomers = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var duplicate = allCustomers.Any(customer =>
                customer.CustomerType == CustomerType.RealCustomer &&
                string.Equals(customer.NationalId?.Trim(), nationalId, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(customer.Id, id, StringComparison.OrdinalIgnoreCase));

            if (duplicate)
            {
                throw new BadRequestException(
                    $"A real customer with NationalId '{nationalId}' already exists.",
                    "duplicate_real_customer_national_id");
            }
        }

        var categoryIds = request.CategoryId.HasValue
            ? new[] { request.CategoryId.Value.ToString() }
            : Array.Empty<string>();

        var updatedCustomer = new Customer
        {
            Id = id,
            Guid = existing.Guid,
            FirstName = request.FirstName,
            LastName = request.LastName,
            PhoneNumber = existing.PhoneNumber,
            CustomerType = CustomerType.RealCustomer,
            BirthDate = request.BirthDate,
            NationalId = nationalId,
            EconomicCode = existing.EconomicCode,
            Email = request.Email,
            Version = existing.Version,
            Addresses = existing.Addresses,
            Phones = existing.Phones,
            CategoryIds = categoryIds
        };

        var saved = await _repository.UpdateAsync(id, updatedCustomer, cancellationToken).ConfigureAwait(false);
        return RealCustomerMapper.ToDto(saved);
    }
}
