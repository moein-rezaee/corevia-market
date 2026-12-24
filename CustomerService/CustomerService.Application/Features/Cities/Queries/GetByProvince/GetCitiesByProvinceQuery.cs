using CustomerService.Application.Features.Cities.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Cities.Queries.GetByProvince;

public sealed record GetCitiesByProvinceQuery(Guid ProvinceId) : IRequest<IReadOnlyCollection<CityDto>>;
