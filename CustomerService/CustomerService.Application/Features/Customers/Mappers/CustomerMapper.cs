using System;
using System.Linq;
using CustomerService.Application.Features.Customers.Dtos;
using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.Customers.Mappers;

public static class CustomerMapper
{
    public static CustomerDto ToDto(Customer customer)
    {
        var id = Guid.TryParse(customer.Id, out var gid) ? gid : Guid.Empty;
        return new CustomerDto(
            id,
            customer.FirstName,
            customer.LastName,
            customer.CompanyName,
            customer.CustomerType,
            customer.Title,
            customer.Code,
            customer.BirthDate,
            customer.NationalId,
            customer.EconomicCode,
            customer.DiscountRate,
            customer.AccountingRemainder,
            customer.RemainderWithoutCheque,
            customer.QuantityCreditRemainder,
            customer.CreditRemainder,
            customer.Email,
            customer.Version,
            customer.Category is null
                ? null
                : new CustomerCategoryDto(
                    Guid.TryParse(customer.Category.Id, out var catId) ? catId : Guid.Empty,
                    customer.Category.Title,
                    customer.Category.Code),
            customer.Addresses.Select(ToDto).ToArray(),
            customer.Phones.Select(ToDto).ToArray());
    }

    public static CustomerAddressDto ToDto(CustomerAddress address)
    {
        var countrySummary = BuildCountrySummary(address);
        var provinceSummary = BuildProvinceSummary(address, countrySummary);
        var citySummary = BuildCitySummary(address, provinceSummary);

        return new CustomerAddressDto(
            Guid.TryParse(address.Id, out var id) ? id : Guid.Empty,
            Guid.TryParse(address.CustomerId, out var cid) ? cid : (Guid?)null,
            address.Title,
            address.IsMain,
            citySummary,
            address.Address,
            address.PostalCode,
            address.Description,
            address.Latitude,
            address.Longitude);
    }

    public static CustomerPhoneDto ToDto(CustomerPhone phone)
    {
        return new CustomerPhoneDto(
            Guid.TryParse(phone.Id, out var id) ? id : (Guid?)null,
            Guid.TryParse(phone.CustomerId, out var cid) ? cid : (Guid?)null,
            phone.Number,
            phone.IsPrimary,
            phone.Description,
            phone.Type);
    }

    public static Customer ToDomain(CustomerDto dto)
    {
        return new Customer
        {
            Id = dto.Id.ToString(),
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            CompanyName = dto.CompanyName,
            CustomerType = dto.CustomerType,
            Title = dto.Title,
            Code = dto.Code,
            BirthDate = dto.BirthDate,
            NationalId = dto.NationalId,
            EconomicCode = dto.EconomicCode,
            DiscountRate = dto.DiscountRate,
            AccountingRemainder = dto.AccountingRemainder,
            RemainderWithoutCheque = dto.RemainderWithoutCheque,
            QuantityCreditRemainder = dto.QuantityCreditRemainder,
            CreditRemainder = dto.CreditRemainder,
            Email = dto.Email,
            Version = dto.Version,
            Category = dto.Category is null
                ? null
                : new CustomerCategory
                {
                    Id = dto.Category.Id.ToString(),
                    Title = dto.Category.Title,
                    Code = dto.Category.Code
                },
            Addresses = dto.Addresses.Select(ToDomain).ToArray(),
            Phones = dto.Phones.Select(ToDomain).ToArray(),
            CategoryIds = dto.Category is null
                ? Array.Empty<string>()
                : new[] { dto.Category.Id.ToString() }
        };
    }

    public static CustomerAddress ToDomain(CustomerAddressDto dto)
    {
        var citySummary = dto.City;
        var provinceSummary = citySummary?.Province;
        var countrySummary = provinceSummary?.Country;

        return new CustomerAddress
        {
            Id = dto.Id.ToString(),
            CustomerId = dto.CustomerId?.ToString(),
            Title = dto.Title,
            IsMain = dto.IsMain,
            CityId = citySummary?.Id.ToString(),
            CityName = citySummary?.Name,
            ProvinceId = provinceSummary?.Id.ToString(),
            ProvinceName = provinceSummary?.Name,
            CountryId = countrySummary?.Id.ToString(),
            CountryName = countrySummary?.Name,
            Address = dto.Address,
            PostalCode = dto.PostalCode,
            Description = dto.Description,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            City = citySummary is null
                ? null
                : new City
                {
                    Id = citySummary.Id.ToString(),
                    Name = citySummary.Name,
                    ProvinceId = string.Empty,
                    CountryId = string.Empty
                },
            Province = provinceSummary is null
                ? null
                : new Province
                {
                    Id = provinceSummary.Id.ToString(),
                    Name = provinceSummary.Name,
                    CountryId = countrySummary?.Id.ToString() ?? string.Empty,
                    Code = provinceSummary.Code
                },
            Country = countrySummary is null
                ? null
                : new Country
                {
                    Id = countrySummary.Id.ToString(),
                    Name = countrySummary.Name,
                    IsoCode = countrySummary.IsoCode
                }
        };
    }

    public static CustomerPhone ToDomain(CustomerPhoneDto dto)
    {
        return new CustomerPhone
        {
            Id = dto.Id?.ToString() ?? string.Empty,
            CustomerId = dto.CustomerId?.ToString(),
            Number = dto.Number,
            IsPrimary = dto.IsPrimary,
            Description = dto.Description,
            Type = dto.Type
        };
    }

    // No direct mapping from create/update inputs; addresses/phones are managed via dedicated endpoints.

    private static CountrySummaryDto? BuildCountrySummary(CustomerAddress address)
    {
        if (address.Country is not null)
        {
            return new CountrySummaryDto(
                Guid.TryParse(address.Country.Id, out var gid) ? gid : Guid.Empty,
                address.Country.Name,
                address.Country.IsoCode);
        }

        if (address.Province is not null && !string.IsNullOrWhiteSpace(address.Province.CountryId))
        {
            return new CountrySummaryDto(
                Guid.TryParse(address.Province.CountryId, out var gid) ? gid : Guid.Empty,
                address.CountryName ?? string.Empty,
                null);
        }

        if (!string.IsNullOrWhiteSpace(address.CountryId))
        {
            return new CountrySummaryDto(
                Guid.TryParse(address.CountryId, out var gid) ? gid : Guid.Empty,
                address.CountryName ?? string.Empty,
                null);
        }

        return null;
    }

    private static ProvinceSummaryDto? BuildProvinceSummary(CustomerAddress address, CountrySummaryDto? countrySummary)
    {
        var resolvedCountry = countrySummary ?? BuildCountrySummary(address);

        if (address.Province is not null)
        {
            return new ProvinceSummaryDto(
                Guid.TryParse(address.Province.Id, out var gid) ? gid : Guid.Empty,
                address.Province.Name,
                address.Province.Code,
                resolvedCountry);
        }

        if (!string.IsNullOrWhiteSpace(address.ProvinceId))
        {
            return new ProvinceSummaryDto(
                Guid.TryParse(address.ProvinceId, out var gid) ? gid : Guid.Empty,
                address.ProvinceName ?? string.Empty,
                null,
                resolvedCountry);
        }

        return null;
    }

    private static CitySummaryDto? BuildCitySummary(CustomerAddress address, ProvinceSummaryDto? provinceSummary)
    {
        if (address.City is not null)
        {
            return new CitySummaryDto(
                Guid.TryParse(address.City.Id, out var gid) ? gid : Guid.Empty,
                address.City.Name,
                provinceSummary);
        }

        if (!string.IsNullOrWhiteSpace(address.CityId))
        {
            return new CitySummaryDto(
                Guid.TryParse(address.CityId, out var gid) ? gid : Guid.Empty,
                address.CityName ?? string.Empty,
                provinceSummary);
        }

        return null;
    }
}
