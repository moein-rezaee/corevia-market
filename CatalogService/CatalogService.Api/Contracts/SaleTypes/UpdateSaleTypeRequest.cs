using CatalogService.Application.Features.SaleTypes.Commands.Update;
using CatalogService.Domain.Entities;

namespace CatalogService.Api.Contracts.SaleTypes;

public sealed record UpdateSaleTypeRequest(string Title, SaleTypeMarket Market, bool IsAvailable)
{
    public UpdateSaleTypeCommand ToCommand(string id) => new(id, Title, Market, IsAvailable);
}
