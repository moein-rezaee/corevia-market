using CustomerService.Application.Features.Categories.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Categories.Queries.GetById;

public sealed record GetCategoryByIdQuery(Guid Id) : IRequest<CategoryDto?>;
