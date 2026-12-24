using CustomerService.Application.Features.Countries.Dtos;
using CustomerService.Application.Features.Countries.Mappers;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Countries.Queries.GetById;

public sealed class GetCountryByIdQueryHandler : IRequestHandler<GetCountryByIdQuery, CountryDto?>
{
    private readonly ICountryRepository _repository;

    public GetCountryByIdQueryHandler(ICountryRepository repository)
    {
        _repository = repository;
    }

    public async Task<CountryDto?> Handle(GetCountryByIdQuery request, CancellationToken cancellationToken)
    {
        var country = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        return country is null ? null : CountryMapper.ToDto(country);
    }
}
