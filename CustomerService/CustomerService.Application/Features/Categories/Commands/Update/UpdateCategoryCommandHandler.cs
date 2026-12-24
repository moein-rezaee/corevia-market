using CustomerService.Application.Features.Categories.Dtos;
using CustomerService.Application.Features.Categories.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Categories.Commands.Update;

public sealed class UpdateCategoryCommandHandler : IRequestHandler<UpdateCategoryCommand, CategoryDto>
{
    private readonly ICustomerCategoryRepository _repository;

    public UpdateCategoryCommandHandler(ICustomerCategoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<CategoryDto> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = new CustomerCategory
        {
            Id = request.Id.ToString(),
            Title = request.Title.Trim(),
            Code = request.Code
        };

        var updated = await _repository.UpdateAsync(request.Id, category, cancellationToken).ConfigureAwait(false);
        return CategoryMapper.ToDto(updated);
    }
}
