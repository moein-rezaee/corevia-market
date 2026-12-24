using CustomerService.Application.Features.Categories.Commands.Create;

namespace CustomerService.Api.Contracts.Categories;

public sealed class CreateCategoryRequest
{
    public string Title { get; init; } = string.Empty;
    public long Code { get; init; }

    public CreateCategoryCommand ToCommand() => new(Title, Code);
}
