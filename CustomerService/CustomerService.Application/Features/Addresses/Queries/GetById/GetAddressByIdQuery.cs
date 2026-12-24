using CustomerService.Application.Features.Addresses.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Addresses.Queries.GetById;

public sealed record GetAddressByIdQuery(Guid Id) : IRequest<AddressDto?>;
