using CustomerService.Application.Features.Countries.Dtos;
using CustomerService.Application.Features.Provinces.Dtos;
using CustomerService.Application.Features.Provinces.Mappers;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Provinces.Queries.GetById;

public sealed class GetProvinceByIdQueryHandler : IRequestHandler<GetProvinceByIdQuery, ProvinceDto?>
{
    private readonly IProvinceRepository _repository;
    private readonly ICountryRepository _countryRepository;

    public GetProvinceByIdQueryHandler(IProvinceRepository repository, ICountryRepository countryRepository)
    {
        _repository = repository;
        _countryRepository = countryRepository;
    }

    public async Task<ProvinceDto?> Handle(GetProvinceByIdQuery request, CancellationToken cancellationToken)
    {
        var province = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (province is null)
        {
            return null;
        }

        var countries = await _countryRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var country = countries.FirstOrDefault(c => c.Id == province.CountryId);
        var countryDto = country is not null
            ? new CountryDto(Guid.TryParse(country.Id, out var gid) ? gid : Guid.Empty, country.Name, country.IsoCode)
            : new CountryDto(Guid.Empty, string.Empty, null);
        return ProvinceMapper.ToDto(province, countryDto);
    }
}
