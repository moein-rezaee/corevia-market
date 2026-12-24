namespace CustomerService.Application.Features.Countries.Dtos;

public sealed record CountryDto(Guid Id, string Name, string? IsoCode);
