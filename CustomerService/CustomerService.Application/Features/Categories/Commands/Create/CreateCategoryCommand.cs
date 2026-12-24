using CustomerService.Application.Features.Categories.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Categories.Commands.Create;

public sealed record CreateCategoryCommand(string Title, long Code) : IRequest<CategoryDto>;
