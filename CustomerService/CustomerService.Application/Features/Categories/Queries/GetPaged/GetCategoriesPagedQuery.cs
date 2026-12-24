using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Features.Categories.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Categories.Queries.GetPaged;

public sealed record GetCategoriesPagedQuery(int PageNumber, int PageSize) : IRequest<PagedResponse<CategoryDto>>;
