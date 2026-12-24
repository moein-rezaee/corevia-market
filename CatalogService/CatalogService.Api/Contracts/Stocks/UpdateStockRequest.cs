using CatalogService.Application.Features.Stocks.Commands.Update;

namespace CatalogService.Api.Contracts.Stocks;

public sealed record UpdateStockRequest(int Code, string Title, bool IsActive)
{
    public UpdateStockCommand ToCommand(string id) => new(id, Code, Title, IsActive);
}
