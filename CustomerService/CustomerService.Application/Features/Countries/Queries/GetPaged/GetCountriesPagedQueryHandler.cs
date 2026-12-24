using System.Linq;
using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Features.Countries.Dtos;
using CustomerService.Application.Features.Countries.Mappers;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Countries.Queries.GetPaged;

public sealed class GetCountriesPagedQueryHandler : IRequestHandler<GetCountriesPagedQuery, PagedResponse<CountryDto>>
{
    private readonly ICountryRepository _repository;

    public GetCountriesPagedQueryHandler(ICountryRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResponse<CountryDto>> Handle(GetCountriesPagedQuery request, CancellationToken cancellationToken)
    {
        var result = await _repository.GetPagedAsync(request.PageNumber, request.PageSize, cancellationToken).ConfigureAwait(false);
        var mapped = result.Items.Select(CountryMapper.ToDto).ToArray();
        return new PagedResponse<CountryDto>(mapped, result.PageNumber, result.PageSize, result.TotalCount);
    }
}
