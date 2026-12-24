using CustomerService.Domain.Entities;
using CustomerService.Infrastructure.SepidarDB.Helpers;
using CustomerService.Infrastructure.SepidarDB.Models;

namespace CustomerService.Infrastructure.SepidarDB.Mappers;

internal static class PartyMapper
{
	public static Customer ToDomain(
	    PartyEntity entity,
	    IReadOnlyDictionary<string, CustomerCategory> categories,
	    IReadOnlyDictionary<int, LocationEntity> locations)
	{
		var customerType = MapCustomerType(entity.SubType);
		var companyName = customerType == CustomerType.LegalCustomer ? entity.Name : null;

		CustomerCategory? category = null;
		IReadOnlyCollection<string> categoryIds = Array.Empty<string>();
		if (entity.CustomerGroupingRef is int groupingRef)
		{
			var categoryId = SepidarBusinessId.Category(groupingRef);
			if (categories.TryGetValue(categoryId, out var resolvedCategory))
			{
				category = resolvedCategory;
				categoryIds = new[] { resolvedCategory.Id };
			}
		}

		var customerId = SepidarBusinessId.Customer(entity.PartyId);

		// Get primary phone from phones collection
		var primaryPhone = entity.Phones.FirstOrDefault(p => p.IsMain == 1)
		    ?? entity.Phones.FirstOrDefault();

		return new Customer
		{
			Id = customerId,
			Guid = entity.Guid,
			FirstName = entity.Name,
			LastName = entity.LastName,
			CompanyName = companyName,
			PhoneNumber = primaryPhone?.Phone,
			CustomerType = customerType,
			BirthDate = entity.BirthDate,
			NationalId = entity.IdentificationCode,
			EconomicCode = entity.EconomicCode,
			Email = entity.Email,
			DiscountRate = entity.DiscountRate,
			AccountingRemainder = entity.CustomerRemaining,
			CreditRemainder = entity.MaximumCredit,
			Version = entity.Version,
			Category = category,
			CategoryIds = categoryIds,
			Addresses = entity.Addresses.Select(a => ToAddress(customerId, a, locations)).ToArray(),
			Phones = entity.Phones.Select(p => ToPhone(customerId, p)).ToArray()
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

	public static CustomerAddress ToAddress(
	    string? customerId,
	    PartyAddressEntity entity,
	    IReadOnlyDictionary<int, LocationEntity> locations)
	{
		City? city = null;
		Province? province = null;
		Country? country = null;

		if (entity.LocationRef is int locationRef && locations.TryGetValue(locationRef, out var cityLocation))
		{
			string? provinceId = null;
			string? countryId = null;

			if (cityLocation.Parent.HasValue && locations.TryGetValue(cityLocation.Parent.Value, out var provinceLocation))
			{
				provinceId = SepidarBusinessId.Province(provinceLocation.LocationId);

				if (provinceLocation.Parent.HasValue && locations.TryGetValue(provinceLocation.Parent.Value, out var countryLocation))
				{
					countryId = SepidarBusinessId.Country(countryLocation.LocationId);
					country = new Country
					{
						Id = SepidarBusinessId.Country(countryLocation.LocationId),
						Name = countryLocation.Title,
						IsoCode = countryLocation.Code
					};
				}

				province = new Province
				{
					Id = provinceId,
					Name = provinceLocation.Title,
					Code = provinceLocation.Code,
					CountryId = countryId ?? string.Empty
				};
			}

			city = new City
			{
				Id = SepidarBusinessId.City(cityLocation.LocationId),
				Name = cityLocation.Title,
				ProvinceId = provinceId ?? string.Empty,
				CountryId = countryId ?? string.Empty
			};
		}

		var addressId = !string.IsNullOrWhiteSpace(entity.Guid)
		    ? entity.Guid
		    : SepidarBusinessId.Address(entity.PartyAddressId);

		return new CustomerAddress
		{
			Id = addressId,
			CustomerId = customerId,
			Title = entity.Title ?? string.Empty,
			IsMain = entity.IsMain == 1,
			CityId = city?.Id,
			CityName = city?.Name,
			ProvinceId = province?.Id,
			ProvinceName = province?.Name,
			CountryId = country?.Id,
			CountryName = country?.Name,
			Address = entity.Address ?? string.Empty,
			PostalCode = entity.ZipCode,
			Latitude = entity.Latitude.HasValue ? (double)entity.Latitude.Value : null,
			Longitude = entity.Longitude.HasValue ? (double)entity.Longitude.Value : null,
			City = city,
			Province = province,
			Country = country
		};
	}

	public static CustomerPhone ToPhone(string customerId, PartyPhoneEntity entity)
	{
		return new CustomerPhone
		{
			Id = SepidarBusinessId.Phone(entity.PartyPhoneId),
			CustomerId = customerId,
			Number = entity.Phone,
			IsPrimary = entity.IsMain == 1
		};
	}

	public static IReadOnlyCollection<Customer> ToDomain(
	    IEnumerable<PartyEntity> entities,
	    IReadOnlyDictionary<string, CustomerCategory> categories,
	    IReadOnlyDictionary<int, LocationEntity> locations)
	{
		return entities.Select(e => ToDomain(e, categories, locations)).ToArray();
	}
}
