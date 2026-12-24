using MediatR;

namespace CustomerService.Application.Features.Cities.Commands.Delete;

public sealed record DeleteCityCommand(Guid Id) : IRequest<Unit>;
