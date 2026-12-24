using CustomerService.Application.Features.Categories.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Categories.Commands.Update;

public sealed record UpdateCategoryCommand(Guid Id, string Title, long Code) : IRequest<CategoryDto>;
