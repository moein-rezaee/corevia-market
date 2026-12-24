using System;
using CustomerService.Application.Features.Categories.Commands.Update;

namespace CustomerService.Api.Contracts.Categories;

public sealed class UpdateCategoryRequest
{
    public string Title { get; init; } = string.Empty;
    public long Code { get; init; }

    public UpdateCategoryCommand ToCommand(Guid id) => new(id, Title, Code);
}
