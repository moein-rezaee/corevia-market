using CatalogService.Application.Features.Currencies.Commands.Create;

namespace CatalogService.Api.Contracts.Currencies;

public sealed record CreateCurrencyRequest(string Title, bool IsMain, int PrecisionCount)
{
    public CreateCurrencyCommand ToCommand() => new(Title, IsMain, PrecisionCount);
}
