using System.Text;
using CustomerService.Application.Features.Addresses.Dtos;
using CustomerService.Application.Features.Addresses.Mappers;
using CustomerService.Application.Features.Customers.Mappers;
using CustomerService.Application.Features.Profiles.Dtos;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.Profiles.Commands.SignupRealCustomerProfile;

public sealed class SignupRealCustomerProfileCommandHandler : IRequestHandler<SignupRealCustomerProfileCommand, SignupProfileDto>
{
    private readonly ICustomerRepository _customerRepository;
    private readonly ICustomerAddressRepository _addressRepository;
    private readonly ICityRepository _cityRepository;

    public SignupRealCustomerProfileCommandHandler(
        ICustomerRepository customerRepository,
        ICustomerAddressRepository addressRepository,
        ICityRepository cityRepository)
    {
        _customerRepository = customerRepository;
        _addressRepository = addressRepository;
        _cityRepository = cityRepository;
    }

    public async Task<SignupProfileDto> Handle(SignupRealCustomerProfileCommand request, CancellationToken cancellationToken)
    {
        var phoneNumber = NormalizePhone(request.PhoneNumber);
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new BadRequestException("Verified phone number is required.", "verified_phone_required");
        }

        var existingCustomer = await _customerRepository.GetByPhoneAsync(phoneNumber, cancellationToken, forceRefresh: true).ConfigureAwait(false);
        if (existingCustomer is not null)
        {
            if (existingCustomer.CustomerType == CustomerType.RealCustomer && !existingCustomer.Addresses.Any())
            {
                var completedAddress = await CreateAddressAsync(existingCustomer, request, cancellationToken).ConfigureAwait(false);
                var completedCustomer = existingCustomer with
                {
                    Addresses = existingCustomer.Addresses.Concat(new[] { completedAddress }).ToArray()
                };

                return new SignupProfileDto(CustomerMapper.ToDto(completedCustomer), AddressMapper.ToDto(completedAddress));
            }

            throw new BadRequestException("A customer profile already exists for the verified phone.", "customer_profile_already_exists");
        }

        var city = await _cityRepository.GetByIdAsync(request.CityId, cancellationToken).ConfigureAwait(false);
        if (city is null)
        {
            throw new BadRequestException("Selected city is invalid.", "invalid_city");
        }

        if (!string.Equals(city.ProvinceId, request.ProvinceId.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException("Selected city does not belong to the selected province.", "invalid_city_province");
        }

        var nationalId = request.NationalId?.Trim();
        if (!string.IsNullOrWhiteSpace(nationalId))
        {
            var allCustomers = await _customerRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var duplicateNationalId = allCustomers.Any(customer =>
                customer.CustomerType == CustomerType.RealCustomer &&
                string.Equals(customer.NationalId?.Trim(), nationalId, StringComparison.OrdinalIgnoreCase));

            if (duplicateNationalId)
            {
                throw new BadRequestException(
                    $"A real customer with NationalId '{nationalId}' already exists.",
                    "duplicate_real_customer_national_id");
            }
        }

        var categoryIds = request.CategoryId.HasValue
            ? new[] { request.CategoryId.Value.ToString() }
            : Array.Empty<string>();

        var address = BuildAddress(request);
        var customer = new Customer
        {
            Guid = Guid.NewGuid().ToString(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName?.Trim(),
            PhoneNumber = phoneNumber,
            CustomerType = CustomerType.RealCustomer,
            BirthDate = request.BirthDate,
            NationalId = nationalId,
            Email = request.Email?.Trim(),
            Addresses = new[] { address },
            Phones = Array.Empty<CustomerPhone>(),
            CategoryIds = categoryIds
        };

        var createdCustomer = await _customerRepository.CreateAsync(customer, cancellationToken).ConfigureAwait(false);
        var createdAddress = createdCustomer.Addresses.FirstOrDefault(a => a.IsMain == true)
            ?? createdCustomer.Addresses.FirstOrDefault()
            ?? address with { CustomerId = createdCustomer.Id };

        var customerDto = CustomerMapper.ToDto(createdCustomer);
        return new SignupProfileDto(customerDto, AddressMapper.ToDto(createdAddress));
    }

    private async Task<CustomerAddress> CreateAddressAsync(
        Customer createdCustomer,
        SignupRealCustomerProfileCommand request,
        CancellationToken cancellationToken)
    {
        var address = BuildAddress(request) with { CustomerId = createdCustomer.Id };

        return await _addressRepository.CreateAsync(address, cancellationToken).ConfigureAwait(false);
    }

    private static CustomerAddress BuildAddress(SignupRealCustomerProfileCommand request) => new()
    {
        Id = Guid.NewGuid().ToString(),
        Title = request.AddressTitle.Trim(),
        CityId = request.CityId.ToString(),
        Address = request.Address.Trim(),
        PostalCode = request.PostalCode?.Trim(),
        IsMain = request.IsMain ?? true,
        Description = request.Description?.Trim(),
        Latitude = request.Latitude,
        Longitude = request.Longitude
    };

    private static string NormalizePhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (char.IsDigit(ch))
            {
                builder.Append(NormalizeDigit(ch));
            }
        }

        var digits = builder.ToString();
        if (digits.StartsWith("98", StringComparison.Ordinal))
        {
            digits = "0" + digits[2..];
        }

        return digits;
    }

    private static char NormalizeDigit(char ch)
    {
        return ch switch
        {
            >= '\u06F0' and <= '\u06F9' => (char)('0' + (ch - '\u06F0')),
            >= '\u0660' and <= '\u0669' => (char)('0' + (ch - '\u0660')),
            _ => ch
        };
    }
}
