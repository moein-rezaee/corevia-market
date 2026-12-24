using System;
using System.Linq;
using CustomerService.Application.Features.RealCustomers.Dtos;
using CustomerService.Application.Features.RealCustomers.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.RealCustomers.Commands.Create;

public sealed class CreateRealCustomerCommandHandler : IRequestHandler<CreateRealCustomerCommand, RealCustomerDto>
{
	private readonly ICustomerRepository _repository;

	public CreateRealCustomerCommandHandler(ICustomerRepository repository)
	{
		_repository = repository;
	}

	public async Task<RealCustomerDto> Handle(CreateRealCustomerCommand request, CancellationToken cancellationToken)
	{
		var nationalId = request.NationalId?.Trim();
		var phoneNumber = request.PhoneNumber?.Trim();
		var email = request.Email?.Trim();
		var firstName = request.FirstName.Trim();
		var lastName = request.LastName?.Trim();

		Customer? existing = null;

		if (!string.IsNullOrWhiteSpace(nationalId))
		{
			existing = await _repository.GetByNationalIdAsync(nationalId, cancellationToken).ConfigureAwait(false);
		}

		if (existing is null && !string.IsNullOrWhiteSpace(phoneNumber))
		{
			existing = await _repository.GetByPhoneAsync(phoneNumber, cancellationToken).ConfigureAwait(false);
		}

		if (existing is null && !string.IsNullOrWhiteSpace(email))
		{
			existing = await _repository.GetByEmailAsync(email, cancellationToken).ConfigureAwait(false);
		}

		if (existing is null)
		{
			existing = await _repository.GetByNameAsync(firstName, lastName, cancellationToken).ConfigureAwait(false);
		}

		if (existing is not null && existing.CustomerType == CustomerType.RealCustomer)
		{
			return RealCustomerMapper.ToDto(existing);
		}

		var categoryIds = request.CategoryId.HasValue
		    ? [request.CategoryId.Value.ToString()]
		    : Array.Empty<string>();

		var domainCustomer = new Customer
		{
			Guid = Guid.NewGuid().ToString(),
			FirstName = firstName,
			LastName = lastName,
			PhoneNumber = phoneNumber,
			CustomerType = CustomerType.RealCustomer,
			BirthDate = request.BirthDate,
			NationalId = nationalId,
			Email = email,
			Addresses = string.IsNullOrWhiteSpace(request.Address)
				? Array.Empty<CustomerAddress>()
				: [new CustomerAddress
				{
					Title = "main",
					IsMain = true,
					Address = request.Address.Trim(),
					CityName = request.City?.Trim(),
					ProvinceName = request.Province?.Trim(),
					PostalCode = request.PostalCode?.Trim()
				}],
			Phones = Array.Empty<CustomerPhone>(),
			CategoryIds = categoryIds
		};

		var created = await _repository.CreateAsync(domainCustomer, cancellationToken).ConfigureAwait(false);
		return RealCustomerMapper.ToDto(created);
	}

}
