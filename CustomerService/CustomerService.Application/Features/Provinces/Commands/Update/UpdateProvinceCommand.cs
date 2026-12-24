using CustomerService.Application.Features.Provinces.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Provinces.Commands.Update;

public sealed record UpdateProvinceCommand(Guid Id, string Name, Guid CountryId, string? Code) : IRequest<ProvinceDto>;
