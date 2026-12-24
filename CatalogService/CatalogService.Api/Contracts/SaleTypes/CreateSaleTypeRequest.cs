using CatalogService.Application.Features.SaleTypes.Commands.Create;
using CatalogService.Domain.Entities;

namespace CatalogService.Api.Contracts.SaleTypes;

public sealed record CreateSaleTypeRequest(string Title, SaleTypeMarket Market, bool IsAvailable)
{
    public CreateSaleTypeCommand ToCommand() => new(Title, Market, IsAvailable);
}
