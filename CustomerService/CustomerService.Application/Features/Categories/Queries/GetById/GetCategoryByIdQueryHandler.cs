using CustomerService.Application.Features.Categories.Dtos;
using CustomerService.Application.Features.Categories.Mappers;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Categories.Queries.GetById;

public sealed class GetCategoryByIdQueryHandler : IRequestHandler<GetCategoryByIdQuery, CategoryDto?>
{
    private readonly ICustomerCategoryRepository _repository;

    public GetCategoryByIdQueryHandler(ICustomerCategoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<CategoryDto?> Handle(GetCategoryByIdQuery request, CancellationToken cancellationToken)
    {
        var category = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        return category is null ? null : CategoryMapper.ToDto(category);
    }
}
