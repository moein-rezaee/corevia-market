using CustomerService.Application.Features.Cities.Dtos;
using CustomerService.Application.Features.Cities.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Cities.Queries.GetById;

public sealed class GetCityByIdQueryHandler : IRequestHandler<GetCityByIdQuery, CityDto?>
{
    private readonly ICityRepository _repository;
    private readonly IProvinceRepository _provinceRepository;
    private readonly ICountryRepository _countryRepository;

    public GetCityByIdQueryHandler(ICityRepository repository, IProvinceRepository provinceRepository, ICountryRepository countryRepository)
    {
        _repository = repository;
        _provinceRepository = provinceRepository;
        _countryRepository = countryRepository;
    }

    public async Task<CityDto?> Handle(GetCityByIdQuery request, CancellationToken cancellationToken)
    {
        var city = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (city is null)
        {
            return null;
        }

        var provincesAll = await _provinceRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var province = provincesAll.FirstOrDefault(p => p.Id == city.ProvinceId);
        var countriesAll = await _countryRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        Country? country = null;
        if (province is not null)
        {
            country = countriesAll.FirstOrDefault(c => c.Id == province.CountryId);
        }
        else
        {
            country = countriesAll.FirstOrDefault(c => c.Id == city.CountryId);
        }

        return CityMapper.ToDto(city, province, country);
    }
}
