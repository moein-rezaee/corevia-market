namespace CustomerService.Infrastructure.Cache.Models;

using CustomerService.Domain.Entities;

internal sealed class AdministrativeDivisionsCache
{
    public Country[] Countries { get; set; } = Array.Empty<Country>();
    public Province[] Provinces { get; set; } = Array.Empty<Province>();
    public City[] Cities { get; set; } = Array.Empty<City>();
}

