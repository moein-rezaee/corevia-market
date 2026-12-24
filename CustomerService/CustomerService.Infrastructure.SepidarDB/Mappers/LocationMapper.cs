using CustomerService.Domain.Entities;
using CustomerService.Infrastructure.SepidarDB.Helpers;
using CustomerService.Infrastructure.SepidarDB.Models;

namespace CustomerService.Infrastructure.SepidarDB.Mappers;

internal static class LocationMapper
{
	public static Country ToCountry(LocationEntity entity)
	{
		return new Country
		{
			Id = SepidarBusinessId.Country(entity.LocationId),
			Name = entity.Title,
			IsoCode = entity.Code
		};
	}

	public static Province ToProvince(LocationEntity entity)
	{
		var countryId = entity.Parent.HasValue
		    ? SepidarBusinessId.Country(entity.Parent.Value)
		    : string.Empty;

		return new Province
		{
			Id = SepidarBusinessId.Province(entity.LocationId),
			Name = entity.Title,
			Code = entity.Code,
			CountryId = countryId
		};
	}

	public static City ToCity(LocationEntity entity, LocationEntity? province)
	{
		var provinceId = entity.Parent.HasValue
		    ? SepidarBusinessId.Province(entity.Parent.Value)
		    : string.Empty;

		var countryId = province?.Parent.HasValue == true
		    ? SepidarBusinessId.Country(province.Parent.Value)
		    : string.Empty;

		return new City
		{
			Id = SepidarBusinessId.City(entity.LocationId),
			Name = entity.Title,
			ProvinceId = provinceId,
			CountryId = countryId
		};
	}

	public static IReadOnlyCollection<Country> ToCountries(IEnumerable<LocationEntity> entities)
	    => entities.Select(ToCountry).ToArray();

	public static IReadOnlyCollection<Province> ToProvinces(IEnumerable<LocationEntity> entities)
	    => entities.Select(ToProvince).ToArray();

	public static IReadOnlyCollection<City> ToCities(IEnumerable<LocationEntity> entities, IReadOnlyDictionary<int, LocationEntity> provinces)
	    => entities.Select(e => ToCity(e, e.Parent.HasValue && provinces.TryGetValue(e.Parent.Value, out var p) ? p : null)).ToArray();
}
