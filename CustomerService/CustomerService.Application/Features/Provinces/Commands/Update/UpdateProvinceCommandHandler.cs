using CustomerService.Application.Features.Provinces.Dtos;
using CustomerService.Application.Features.Provinces.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;
using CustomerService.Application.Features.Countries.Dtos;

namespace CustomerService.Application.Features.Provinces.Commands.Update;

public sealed class UpdateProvinceCommandHandler : IRequestHandler<UpdateProvinceCommand, ProvinceDto>
{
    private readonly IProvinceRepository _repository;
    private readonly ICountryRepository _countryRepository;

    public UpdateProvinceCommandHandler(IProvinceRepository repository, ICountryRepository countryRepository)
    {
        _repository = repository;
        _countryRepository = countryRepository;
    }

    public async Task<ProvinceDto> Handle(UpdateProvinceCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new NotFoundException($"Province '{request.Id}' not found.");
        }

        var domain = new Province
        {
            Id = existing.Id,
            Name = request.Name,
            CountryId = existing.CountryId,
            Code = request.Code
        };

        try
        {
            var updated = await _repository.UpdateAsync(request.Id, domain, cancellationToken).ConfigureAwait(false);
            var countriesAll = await _countryRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var country = countriesAll.FirstOrDefault(c => c.Id == updated.CountryId);
            var countryDto = country is not null
                ? new CountryDto(Guid.TryParse(country.Id, out var gid) ? gid : Guid.Empty, country.Name, country.IsoCode)
                : new CountryDto(Guid.Empty, string.Empty, null);
            return ProvinceMapper.ToDto(updated, countryDto);
        }
        catch (NotSupportedException ex)
        {
            throw new BadRequestException("Province update is not available yet.", "province_update_not_supported", innerException: ex);
        }
    }
}
