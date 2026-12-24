using CustomerService.Application.Features.Cities.Dtos;
using CustomerService.Application.Features.Cities.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.Cities.Commands.Update;

public sealed class UpdateCityCommandHandler : IRequestHandler<UpdateCityCommand, CityDto>
{
    private readonly ICityRepository _repository;
    private readonly IProvinceRepository _provinceRepository;
    private readonly ICountryRepository _countryRepository;

    public UpdateCityCommandHandler(ICityRepository repository, IProvinceRepository provinceRepository, ICountryRepository countryRepository)
    {
        _repository = repository;
        _provinceRepository = provinceRepository;
        _countryRepository = countryRepository;
    }

    public async Task<CityDto> Handle(UpdateCityCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new NotFoundException($"City '{request.Id}' not found.");
        }

        var domain = new City
        {
            Id = existing.Id,
            Name = request.Name,
            ProvinceId = existing.ProvinceId,
            CountryId = existing.CountryId
        };

        try
        {
            var updated = await _repository.UpdateAsync(request.Id, domain, cancellationToken).ConfigureAwait(false);
            var provincesAll = await _provinceRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var province = provincesAll.FirstOrDefault(p => p.Id == updated.ProvinceId);
            var countriesAll = await _countryRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            Country? country = province is not null
                ? countriesAll.FirstOrDefault(c => c.Id == province.CountryId)
                : countriesAll.FirstOrDefault(c => c.Id == updated.CountryId);

            return CityMapper.ToDto(updated, province, country);
        }
        catch (NotSupportedException ex)
        {
            throw new BadRequestException("City update is not available yet.", "city_update_not_supported", innerException: ex);
        }
    }
}
