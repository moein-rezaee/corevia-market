using CatalogService.Application.Features.Stocks.Commands.Create;

namespace CatalogService.Api.Contracts.Stocks;

public sealed record CreateStockRequest(int Code, string Title, bool IsActive)
{
    public CreateStockCommand ToCommand() => new(Code, Title, IsActive);
}
