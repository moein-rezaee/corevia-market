using CustomerService.Application.Features.Provinces.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Provinces.Queries.GetById;

public sealed record GetProvinceByIdQuery(Guid Id) : IRequest<ProvinceDto?>;
