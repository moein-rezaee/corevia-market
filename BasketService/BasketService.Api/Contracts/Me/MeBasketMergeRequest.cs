namespace BasketService.Api.Contracts.Me;

public sealed record MeBasketMergeRequest(
    IReadOnlyCollection<MeBasketMergeItemRequest> GuestBasketItems);

public sealed record MeBasketMergeItemRequest(
    Guid ItemId,
    Guid? SaleTypeId,
    Guid? UnitId,
    decimal Quantity);
