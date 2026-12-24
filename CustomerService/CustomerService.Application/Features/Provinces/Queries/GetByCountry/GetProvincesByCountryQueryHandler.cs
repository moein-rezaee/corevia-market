using System;
using System.Collections.Generic;
using System.Linq;
using CustomerService.Application.Features.Countries.Dtos;
using CustomerService.Application.Features.Provinces.Dtos;
using CustomerService.Application.Features.Provinces.Mappers;
using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.Provinces.Queries.GetByCountry;

public sealed class GetProvincesByCountryQueryHandler : IRequestHandler<GetProvincesByCountryQuery, IReadOnlyCollection<ProvinceDto>>
{
    private readonly IProvinceRepository _provinceRepository;
    private readonly ICountryRepository _countryRepository;

    public GetProvincesByCountryQueryHandler(IProvinceRepository provinceRepository, ICountryRepository countryRepository)
    {
        _provinceRepository = provinceRepository;
        _countryRepository = countryRepository;
    }

    public async Task<IReadOnlyCollection<ProvinceDto>> Handle(GetProvincesByCountryQuery request, CancellationToken cancellationToken)
    {
        var country = await _countryRepository.GetByIdAsync(request.CountryId, cancellationToken).ConfigureAwait(false);
        if (country is null)
        {
            throw new NotFoundException($"Country '{request.CountryId}' not found.");
        }

        var provinces = await _provinceRepository.GetByCountryAsync(request.CountryId, cancellationToken).ConfigureAwait(false);
        if (provinces.Count == 0)
        {
            return Array.Empty<ProvinceDto>();
        }

        var countryDto = new CountryDto(request.CountryId, country.Name, country.IsoCode);
        return provinces
            .Select(province => ProvinceMapper.ToDto(province, countryDto))
            .ToArray();
    }
}
