using System.Linq;
using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Features.Countries.Dtos;
using CustomerService.Application.Features.Provinces.Dtos;
using CustomerService.Application.Features.Provinces.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Provinces.Queries.GetPaged;

public sealed class GetProvincesPagedQueryHandler : IRequestHandler<GetProvincesPagedQuery, PagedResponse<ProvinceDto>>
{
    private readonly IProvinceRepository _repository;
    private readonly ICountryRepository _countryRepository;

    public GetProvincesPagedQueryHandler(IProvinceRepository repository, ICountryRepository countryRepository)
    {
        _repository = repository;
        _countryRepository = countryRepository;
    }

    public async Task<PagedResponse<ProvinceDto>> Handle(GetProvincesPagedQuery request, CancellationToken cancellationToken)
    {
        var result = await _repository.GetPagedAsync(request.PageNumber, request.PageSize, cancellationToken).ConfigureAwait(false);
        var countries = (await _countryRepository.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToDictionary(c => c.Id);
        var mapped = result.Items.Select(province =>
        {
            countries.TryGetValue(province.CountryId, out var country);
            var countryDto = country is not null
                ? new CountryDto(Guid.TryParse(country.Id, out var gid) ? gid : Guid.Empty, country.Name, country.IsoCode)
                : new CountryDto(Guid.Empty, string.Empty, null);
            return ProvinceMapper.ToDto(province, countryDto);
        }).ToArray();
        return new PagedResponse<ProvinceDto>(mapped, result.PageNumber, result.PageSize, result.TotalCount);
    }
}
