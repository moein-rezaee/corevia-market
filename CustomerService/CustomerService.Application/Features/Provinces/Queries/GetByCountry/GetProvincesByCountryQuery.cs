using System;
using System.Collections.Generic;
using CustomerService.Application.Features.Provinces.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Provinces.Queries.GetByCountry;

public sealed record GetProvincesByCountryQuery(Guid CountryId) : IRequest<IReadOnlyCollection<ProvinceDto>>;
