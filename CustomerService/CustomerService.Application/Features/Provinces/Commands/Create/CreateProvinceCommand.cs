using CustomerService.Application.Features.Provinces.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Provinces.Commands.Create;

public sealed record CreateProvinceCommand(string Name, Guid CountryId, string? Code) : IRequest<ProvinceDto>;
