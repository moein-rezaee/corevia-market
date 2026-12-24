using CustomerService.Application.Features.Cities.Dtos;
using CustomerService.Application.Features.Cities.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.Cities.Commands.Create;

public sealed class CreateCityCommandHandler : IRequestHandler<CreateCityCommand, CityDto>
{
    private readonly ICityRepository _repository;
    private readonly IProvinceRepository _provinceRepository;
    private readonly ICountryRepository _countryRepository;

    public CreateCityCommandHandler(ICityRepository repository, IProvinceRepository provinceRepository, ICountryRepository countryRepository)
    {
        _repository = repository;
        _provinceRepository = provinceRepository;
        _countryRepository = countryRepository;
    }

    public async Task<CityDto> Handle(CreateCityCommand request, CancellationToken cancellationToken)
    {
        var domain = new City
        {
            Name = request.Name,
            ProvinceId = string.Empty,
            CountryId = string.Empty
        };

        try
        {
            var created = await _repository.CreateAsync(domain, cancellationToken).ConfigureAwait(false);
            var provincesAll = await _provinceRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var province = provincesAll.FirstOrDefault(p => p.Id == created.ProvinceId);
            var countriesAll = await _countryRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            Country? country = province is not null
                ? countriesAll.FirstOrDefault(c => c.Id == province.CountryId)
                : countriesAll.FirstOrDefault(c => c.Id == created.CountryId);

            return CityMapper.ToDto(created, province, country);
        }
        catch (NotSupportedException ex)
        {
            throw new BadRequestException("City creation is not available yet.", "city_creation_not_supported", innerException: ex);
        }
    }
}
