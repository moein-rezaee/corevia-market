using System;
using System.Collections.Generic;
using System.Linq;
using CustomerService.Domain.Entities;
using CustomerService.Infrastructure.Sepidar.Helpers;
using CustomerService.Infrastructure.Sepidar.Models;

namespace CustomerService.Infrastructure.Sepidar.Mappers;

internal static class SepidarCustomerMapper
{
    public static Customer ToDomain(
        SepidarCustomerModel model,
        IReadOnlyDictionary<string, CustomerCategory> categories,
        IReadOnlyDictionary<string, City> cities,
        IReadOnlyDictionary<string, Province> provinces,
        IReadOnlyDictionary<string, Country> countries)
    {
        var customerType = MapCustomerType(model.CustomerType);
        var companyName = customerType == CustomerType.LegalCustomer ? model.FirstName : null;
        CustomerCategory? category = null;
        IReadOnlyCollection<string> categoryIds = Array.Empty<string>();
        if (model.GroupingRef is int groupingRef)
        {
            var categoryId = SepidarBusinessId.Category(groupingRef);
            if (categories.TryGetValue(categoryId, out var resolvedCategory))
            {
                category = resolvedCategory;
                categoryIds = new[] { resolvedCategory.Id };
            }
        }

        var customerId = SepidarBusinessId.Customer(model.CustomerId);

        return new Customer
        {
            Id = customerId,
            Guid = model.Guid,
            FirstName = model.FirstName,
            LastName = model.LastName,
            CompanyName = companyName,
            Title = model.Title,
            Code = model.Code,
            PhoneNumber = model.PhoneNumber,
            CustomerType = customerType,
            BirthDate = model.BirthDate,
            NationalId = model.NationalId,
            EconomicCode = model.EconomicCode,
            DiscountRate = model.DiscountRate,
            AccountingRemainder = model.AccountingRemainder,
            RemainderWithoutCheque = model.RemainderWithoutCheque,
            QuantityCreditRemainder = model.QuantityCreditRemainder,
            CreditRemainder = model.CreditRemainder,
            Email = model.Email,
            Version = model.Version,
            Category = category,
            CategoryIds = categoryIds,
            Addresses = model.Addresses.Select(address => ToDomain(customerId, address, cities, provinces, countries)).ToArray(),
            Phones = BuildPhones(model, customerId).ToArray()
        };
    }

    private static CustomerType? MapCustomerType(int? value)
    {
        if (value is null)
        {
            return null;
        }

        return Enum.IsDefined(typeof(CustomerType), value.Value)
            ? (CustomerType)value.Value
            : null;
    }

    private static IEnumerable<CustomerPhone> BuildPhones(SepidarCustomerModel model, string customerId)
    {
        if (string.IsNullOrWhiteSpace(model.PhoneNumber))
        {
            return Array.Empty<CustomerPhone>();
        }

        var phoneIdSeed = Math.Abs(model.CustomerId * 100 + 1);

        return new[]
        {
            new CustomerPhone
            {
                Id = SepidarBusinessId.Phone(phoneIdSeed),
                CustomerId = customerId,
                Number = model.PhoneNumber!,
                IsPrimary = true
            }
        };
    }

    public static CustomerAddress ToDomain(
        string? customerId,
        SepidarCustomerAddressModel model,
        IReadOnlyDictionary<string, City> cities,
        IReadOnlyDictionary<string, Province> provinces,
        IReadOnlyDictionary<string, Country> countries)
    {
        City? city = null;
        Province? province = null;
        Country? country = null;

        if (model.CityRef is int cityProvId)
        {
            var cityId = SepidarBusinessId.City(cityProvId);
            if (cities.TryGetValue(cityId, out var cityLookup))
            {
                city = cityLookup;
                if (provinces.TryGetValue(cityLookup.ProvinceId, out var provinceLookup))
                {
                    province = provinceLookup;
                }

                var countryId = province?.CountryId ?? cityLookup.CountryId;
                if (countries.TryGetValue(countryId, out var countryLookup))
                {
                    country = countryLookup;
                }
            }
        }

        // Always prefer Sepidar business-id when provider address reference exists.
        // OrderService resolves AddressRef from this business-id at checkout.
        var addressId = model.AddressId.HasValue
            ? SepidarBusinessId.Address(model.AddressId.Value)
            : !string.IsNullOrWhiteSpace(model.Guid)
                ? model.Guid!
                : Guid.NewGuid().ToString();

        return new CustomerAddress
        {
            Id = addressId,
            CustomerId = customerId,
            Title = model.Title ?? string.Empty,
            IsMain = model.IsMain,
            CityId = city?.Id,
            CityName = city?.Name,
            ProvinceId = province?.Id,
            ProvinceName = province?.Name,
            CountryId = country?.Id,
            CountryName = country?.Name,
            Address = model.Address,
            PostalCode = model.PostalCode ?? model.ZipCode,
            Latitude = model.Latitude,
            Longitude = model.Longitude,
            City = city,
            Province = province,
            Country = country
        };
    }
}
