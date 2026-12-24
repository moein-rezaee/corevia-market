using CustomerService.Application.Features.Provinces.Dtos;
using CustomerService.Application.Features.Provinces.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;
using CustomerService.Application.Features.Countries.Dtos;

namespace CustomerService.Application.Features.Provinces.Commands.Create;

public sealed class CreateProvinceCommandHandler : IRequestHandler<CreateProvinceCommand, ProvinceDto>
{
    private readonly IProvinceRepository _repository;
    private readonly ICountryRepository _countryRepository;

    public CreateProvinceCommandHandler(IProvinceRepository repository, ICountryRepository countryRepository)
    {
        _repository = repository;
        _countryRepository = countryRepository;
    }

    public async Task<ProvinceDto> Handle(CreateProvinceCommand request, CancellationToken cancellationToken)
    {
        var domain = new Province
        {
            Name = request.Name,
            CountryId = string.Empty,
            Code = request.Code
        };

        try
        {
            var created = await _repository.CreateAsync(domain, cancellationToken).ConfigureAwait(false);
            var countries = await _countryRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var country = countries.FirstOrDefault(c => c.Id == created.CountryId);
            var countryDto = country is not null
                ? new CountryDto(Guid.TryParse(country.Id, out var gid) ? gid : Guid.Empty, country.Name, country.IsoCode)
                : new CountryDto(Guid.Empty, string.Empty, null);
            return ProvinceMapper.ToDto(created, countryDto);
        }
        catch (NotSupportedException ex)
        {
            throw new BadRequestException("Province creation is not available yet.", "province_creation_not_supported", innerException: ex);
        }
    }
}
