using System.Linq;
using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Features.Categories.Dtos;
using CustomerService.Application.Features.Categories.Mappers;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Categories.Queries.GetPaged;

public sealed class GetCategoriesPagedQueryHandler : IRequestHandler<GetCategoriesPagedQuery, PagedResponse<CategoryDto>>
{
    private readonly ICustomerCategoryRepository _repository;

    public GetCategoriesPagedQueryHandler(ICustomerCategoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResponse<CategoryDto>> Handle(GetCategoriesPagedQuery request, CancellationToken cancellationToken)
    {
        var result = await _repository.GetPagedAsync(request.PageNumber, request.PageSize, cancellationToken).ConfigureAwait(false);
        var mapped = result.Items.Select(CategoryMapper.ToDto).ToArray();
        return new PagedResponse<CategoryDto>(mapped, result.PageNumber, result.PageSize, result.TotalCount);
    }
}
