using MediatR;

namespace CustomerService.Application.Features.Provinces.Commands.Delete;

public sealed record DeleteProvinceCommand(Guid Id) : IRequest<Unit>;
