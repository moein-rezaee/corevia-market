using CatalogService.Application.Features.Currencies.Commands.Update;

namespace CatalogService.Api.Contracts.Currencies;

public sealed record UpdateCurrencyRequest(string Title, bool IsMain, int PrecisionCount)
{
    public UpdateCurrencyCommand ToCommand(string id) => new(id, Title, IsMain, PrecisionCount);
}
