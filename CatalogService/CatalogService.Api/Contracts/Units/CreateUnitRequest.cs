using CatalogService.Application.Features.Units.Commands.Create;

namespace CatalogService.Api.Contracts.Units;

public sealed record CreateUnitRequest(string Title)
{
    public CreateUnitCommand ToCommand() => new(Title);
}
