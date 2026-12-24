using CustomerService.Application.Features.Categories.Dtos;
using CustomerService.Application.Features.Categories.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Categories.Commands.Create;

public sealed class CreateCategoryCommandHandler : IRequestHandler<CreateCategoryCommand, CategoryDto>
{
    private readonly ICustomerCategoryRepository _repository;

    public CreateCategoryCommandHandler(ICustomerCategoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<CategoryDto> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = new CustomerCategory
        {
            Id = Guid.NewGuid().ToString(),
            Title = request.Title.Trim(),
            Code = request.Code
        };

        var created = await _repository.CreateAsync(category, cancellationToken).ConfigureAwait(false);
        return CategoryMapper.ToDto(created);
    }
}
