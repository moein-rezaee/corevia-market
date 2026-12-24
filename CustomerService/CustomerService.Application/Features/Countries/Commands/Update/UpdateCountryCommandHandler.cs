using CustomerService.Application.Features.Countries.Dtos;
using CustomerService.Application.Features.Countries.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace CustomerService.Application.Features.Countries.Commands.Update;

public sealed class UpdateCountryCommandHandler : IRequestHandler<UpdateCountryCommand, CountryDto>
{
    private readonly ICountryRepository _repository;

    public UpdateCountryCommandHandler(ICountryRepository repository)
    {
        _repository = repository;
    }

    public async Task<CountryDto> Handle(UpdateCountryCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new NotFoundException($"Country '{request.Id}' not found.");
        }

        var domain = new Country
        {
            Id = existing.Id,
            Name = request.Name,
            IsoCode = request.IsoCode
        };

        try
        {
            var updated = await _repository.UpdateAsync(request.Id, domain, cancellationToken).ConfigureAwait(false);
            return CountryMapper.ToDto(updated);
        }
        catch (NotSupportedException ex)
        {
            throw new BadRequestException("Country update is not available yet.", "country_update_not_supported", innerException: ex);
        }
    }
}
