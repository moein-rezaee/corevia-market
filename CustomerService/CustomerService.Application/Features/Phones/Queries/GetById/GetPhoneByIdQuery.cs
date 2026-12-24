using CustomerService.Application.Features.Phones.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Phones.Queries.GetById;

public sealed record GetPhoneByIdQuery(Guid Id) : IRequest<PhoneDto?>;
