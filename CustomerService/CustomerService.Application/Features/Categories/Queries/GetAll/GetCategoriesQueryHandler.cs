using System.Linq;
using CustomerService.Application.Features.Categories.Dtos;
using CustomerService.Application.Features.Categories.Mappers;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Categories.Queries.GetAll;

public sealed class GetCategoriesQueryHandler : IRequestHandler<GetCategoriesQuery, IReadOnlyCollection<CategoryDto>>
{
    private readonly ICustomerCategoryRepository _repository;

    public GetCategoriesQueryHandler(ICustomerCategoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<CategoryDto>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken)
    {
        var categories = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return categories.Select(CategoryMapper.ToDto).ToArray();
    }
}
