using CustomerService.Application.Features.Categories.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Categories.Queries.GetAll;

public sealed record GetCategoriesQuery() : IRequest<IReadOnlyCollection<CategoryDto>>;
