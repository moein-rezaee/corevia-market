using MediatR;

namespace CustomerService.Application.Features.Categories.Commands.Delete;

public sealed record DeleteCategoryCommand(Guid Id) : IRequest<Unit>;
