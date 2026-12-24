using System.Linq;
using CustomerService.Application.Features.Countries.Dtos;
using CustomerService.Application.Features.Countries.Mappers;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Countries.Queries.GetAll;

public sealed class GetCountriesQueryHandler : IRequestHandler<GetCountriesQuery, IReadOnlyCollection<CountryDto>>
{
    private readonly ICountryRepository _repository;

    public GetCountriesQueryHandler(ICountryRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<CountryDto>> Handle(GetCountriesQuery request, CancellationToken cancellationToken)
    {
        var countries = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return countries.Select(CountryMapper.ToDto).ToArray();
    }
}
