using CatalogService.Application.Features.Units.Commands.Update;

namespace CatalogService.Api.Contracts.Units;

public sealed record UpdateUnitRequest(string Title)
{
    public UpdateUnitCommand ToCommand(string id) => new(id, Title);
}
