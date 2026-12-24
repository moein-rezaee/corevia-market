using System.Linq;
using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Features.Cities.Dtos;
using CustomerService.Application.Features.Cities.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Cities.Queries.GetPaged;

public sealed class GetCitiesPagedQueryHandler : IRequestHandler<GetCitiesPagedQuery, PagedResponse<CityDto>>
{
    private readonly ICityRepository _repository;
    private readonly IProvinceRepository _provinceRepository;
    private readonly ICountryRepository _countryRepository;

    public GetCitiesPagedQueryHandler(ICityRepository repository, IProvinceRepository provinceRepository, ICountryRepository countryRepository)
    {
        _repository = repository;
        _provinceRepository = provinceRepository;
        _countryRepository = countryRepository;
    }

    public async Task<PagedResponse<CityDto>> Handle(GetCitiesPagedQuery request, CancellationToken cancellationToken)
    {
        var result = await _repository.GetPagedAsync(request.PageNumber, request.PageSize, cancellationToken).ConfigureAwait(false);
        var provinces = (await _provinceRepository.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToDictionary(p => p.Id);
        var countries = (await _countryRepository.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToDictionary(c => c.Id);

        var mapped = result.Items.Select(city =>
        {
            provinces.TryGetValue(city.ProvinceId, out var province);
            Country? country = null;
            if (province is not null)
            {
                countries.TryGetValue(province.CountryId, out country);
            }
            else
            {
                countries.TryGetValue(city.CountryId, out country);
            }
            return CityMapper.ToDto(city, province, country);
        }).ToArray();
        return new PagedResponse<CityDto>(mapped, result.PageNumber, result.PageSize, result.TotalCount);
    }
}
