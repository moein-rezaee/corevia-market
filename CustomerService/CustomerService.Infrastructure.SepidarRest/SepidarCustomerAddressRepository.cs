using System;
using System.Globalization;
using System.Linq;
using BusinessIdExtension.Core;
using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.Cache;
using ErrorHandling.Core.Exceptions;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace CustomerService.Infrastructure.Sepidar;

internal sealed class SepidarCustomerAddressRepository : ICustomerAddressRepository
{
    private readonly SepidarDataCache _dataCache;

    public SepidarCustomerAddressRepository(SepidarDataCache dataCache)
    {
        _dataCache = dataCache;
    }

    public async Task<IReadOnlyCollection<CustomerAddress>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await FlattenAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<PagedResult<CustomerAddress>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var addresses = await FlattenAsync(cancellationToken).ConfigureAwait(false);
        var total = addresses.Count;
        var items = addresses.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray();
        return new PagedResult<CustomerAddress>(items, pageNumber, pageSize, total);
    }

    public async Task<CustomerAddress?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var addresses = await FlattenAsync(cancellationToken).ConfigureAwait(false);
        var idStr = id.ToString();
        return addresses.FirstOrDefault(a => string.Equals(a.Id, idStr, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<CustomerAddress> CreateAsync(CustomerAddress address, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(address.CustomerId))
        {
            throw new BadRequestException("Customer id is required for address creation.", "address_customer_id_required");
        }

        var customers = await _dataCache.GetCustomersAsync(cancellationToken).ConfigureAwait(false);
        var customer = customers.FirstOrDefault(c => string.Equals(c.Id, address.CustomerId, StringComparison.OrdinalIgnoreCase));
        if (customer is null)
        {
            throw new NotFoundException($"Customer '{address.CustomerId}' not found.");
        }

        var customerProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, customer.Id);
        if (customerProviderId is null)
        {
            throw new BadRequestException("Customer identifier is missing for Sepidar update.", "customer_numeric_id_missing");
        }

        var trimmedPostal = address.PostalCode?.Trim();
        if (!string.IsNullOrWhiteSpace(trimmedPostal))
        {
            var duplicatePostal = customers
                .SelectMany(c => c.Addresses)
                .Any(existing => string.Equals(existing.PostalCode?.Trim(), trimmedPostal, StringComparison.OrdinalIgnoreCase));

            if (duplicatePostal)
            {
                throw new BadRequestException($"Postal code '{trimmedPostal}' already exists.", "duplicate_address_postal_code");
            }
        }

        string newId;
        do
        {
            newId = Guid.NewGuid().ToString();
        }
        while (customers.SelectMany(c => c.Addresses).Any(a => string.Equals(a.Id, newId, StringComparison.OrdinalIgnoreCase)));
        var resolvedAddress = await ResolveAddressAsync(
            address with
            {
                Id = newId,
                PostalCode = trimmedPostal ?? address.PostalCode,
                Title = address.Title,
                Address = address.Address,
                Description = address.Description?.Trim(),
                CustomerId = customer.Id,
                CityId = address.CityId
            },
            cancellationToken).ConfigureAwait(false);

        var updatedAddresses = customer.Addresses.Concat(new[] { resolvedAddress }).ToArray();
        var updatedCustomer = customer with { Addresses = updatedAddresses };

        var savedCustomer = await _dataCache.UpdateCustomerAsync(customerProviderId.Value, updatedCustomer, cancellationToken).ConfigureAwait(false);

        var newlyAdded = savedCustomer.Addresses.FirstOrDefault(a => !customer.Addresses.Any(existing => string.Equals(existing.Id, a.Id, StringComparison.OrdinalIgnoreCase)));
        newlyAdded ??= savedCustomer.Addresses.FirstOrDefault(a => string.Equals(a.PostalCode, resolvedAddress.PostalCode, StringComparison.OrdinalIgnoreCase));
        newlyAdded ??= savedCustomer.Addresses.FirstOrDefault(a => string.Equals(a.Id, resolvedAddress.Id, StringComparison.OrdinalIgnoreCase));

        return newlyAdded ?? resolvedAddress;
    }

    public async Task<CustomerAddress> UpdateAsync(Guid id, CustomerAddress address, CancellationToken cancellationToken)
    {
        var idStr = id.ToString();
        var customers = await _dataCache.GetCustomersAsync(cancellationToken).ConfigureAwait(false);

        var customer = customers.FirstOrDefault(c => c.Addresses.Any(a => string.Equals(a.Id, idStr, StringComparison.OrdinalIgnoreCase)));
        if (customer is null)
        {
            throw new NotFoundException($"Address '{id}' not found.");
        }

        var customerProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, customer.Id);
        if (customerProviderId is null)
        {
            throw new BadRequestException("Customer identifier is missing for Sepidar update.", "customer_numeric_id_missing");
        }

        var existingAddress = customer.Addresses.First(a => string.Equals(a.Id, idStr, StringComparison.OrdinalIgnoreCase));

        var trimmedPostal = address.PostalCode?.Trim();
        if (!string.IsNullOrWhiteSpace(trimmedPostal))
        {
            var duplicatePostal = customers
                .SelectMany(c => c.Addresses)
                .Any(existing => !string.Equals(existing.Id, idStr, StringComparison.OrdinalIgnoreCase)
                                && string.Equals(existing.PostalCode?.Trim(), trimmedPostal, StringComparison.OrdinalIgnoreCase));

            if (duplicatePostal)
            {
                throw new BadRequestException($"Postal code '{trimmedPostal}' already exists.", "duplicate_address_postal_code");
            }
        }

        var mergedAddress = existingAddress with
        {
            Title = string.IsNullOrWhiteSpace(address.Title) ? existingAddress.Title : address.Title,
            Address = string.IsNullOrWhiteSpace(address.Address) ? existingAddress.Address : address.Address,
            PostalCode = trimmedPostal ?? existingAddress.PostalCode,
            Description = address.Description?.Trim() ?? existingAddress.Description,
            IsMain = address.IsMain ?? existingAddress.IsMain,
            Latitude = address.Latitude ?? existingAddress.Latitude,
            Longitude = address.Longitude ?? existingAddress.Longitude,
            CityId = address.CityId ?? existingAddress.CityId,
            CustomerId = existingAddress.CustomerId
        };

        var resolvedAddress = await ResolveAddressAsync(mergedAddress, cancellationToken).ConfigureAwait(false);

        var updatedAddresses = customer.Addresses
            .Select(a => string.Equals(a.Id, idStr, StringComparison.OrdinalIgnoreCase) ? resolvedAddress : a)
            .ToArray();

        var updatedCustomer = customer with { Addresses = updatedAddresses };
        var savedCustomer = await _dataCache.UpdateCustomerAsync(customerProviderId.Value, updatedCustomer, cancellationToken).ConfigureAwait(false);

        var savedAddress = savedCustomer.Addresses.FirstOrDefault(a => string.Equals(a.Id, resolvedAddress.Id, StringComparison.OrdinalIgnoreCase));
        return savedAddress ?? resolvedAddress;
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
        => Task.FromException(new BadRequestException("Address deletion is not supported yet.", "address_deletion_not_supported"));

    private async Task<CustomerAddress> ResolveAddressAsync(CustomerAddress address, CancellationToken cancellationToken)
    {
        var (countries, provinces, cities) = await _dataCache.GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);

        City? city = null;
        if (!string.IsNullOrWhiteSpace(address.CityId))
        {
            city = cities.FirstOrDefault(c => string.Equals(c.Id, address.CityId, StringComparison.OrdinalIgnoreCase));
        }

        if (city is null)
        {
            throw new BadRequestException("Selected city is invalid.", "invalid_city");
        }

        var province = provinces.FirstOrDefault(p => string.Equals(p.Id, city.ProvinceId, StringComparison.OrdinalIgnoreCase));
        var countryId = province?.CountryId ?? city.CountryId;
        var country = countries.FirstOrDefault(c => string.Equals(c.Id, countryId, StringComparison.OrdinalIgnoreCase));

        return address with
        {
            Title = address.Title?.Trim() ?? string.Empty,
            Address = address.Address?.Trim() ?? string.Empty,
            PostalCode = address.PostalCode?.Trim(),
            CityId = city.Id,
            CityName = city.Name,
            ProvinceId = province?.Id,
            ProvinceName = province?.Name,
            CountryId = country?.Id,
            CountryName = country?.Name,
            City = city,
            Province = province,
            Country = country
        };
    }

    private async Task<IReadOnlyCollection<CustomerAddress>> FlattenAsync(CancellationToken cancellationToken)
    {
        var customers = await _dataCache.GetCustomersAsync(cancellationToken).ConfigureAwait(false);
        var addresses = customers
            .SelectMany(c => c.Addresses.Select(address => address with { CustomerId = c.Id }))
            .ToArray();
        return addresses;
    }
}
