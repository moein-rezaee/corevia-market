using MediatR;

namespace CustomerService.Application.Features.Countries.Commands.Delete;

public sealed record DeleteCountryCommand(Guid Id) : IRequest<Unit>;
