using CustomerService.Application.Features.Countries.Dtos;
using CustomerService.Application.Features.Countries.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.Countries.Commands.Create;

public sealed class CreateCountryCommandHandler : IRequestHandler<CreateCountryCommand, CountryDto>
{
    private readonly ICountryRepository _repository;

    public CreateCountryCommandHandler(ICountryRepository repository)
    {
        _repository = repository;
    }

    public async Task<CountryDto> Handle(CreateCountryCommand request, CancellationToken cancellationToken)
    {
        var domain = new Country
        {
            Name = request.Name,
            IsoCode = request.IsoCode
        };

        try
        {
            var created = await _repository.CreateAsync(domain, cancellationToken).ConfigureAwait(false);
            return CountryMapper.ToDto(created);
        }
        catch (NotSupportedException ex)
        {
            throw new BadRequestException("Country creation is not available yet.", "country_creation_not_supported", innerException: ex);
        }
    }
}
