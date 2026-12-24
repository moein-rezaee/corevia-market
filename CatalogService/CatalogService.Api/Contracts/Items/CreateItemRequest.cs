using CatalogService.Application.Features.Items.Commands.Create;
using CatalogService.Domain.Entities;

namespace CatalogService.Api.Contracts.Items;

public sealed class CreateItemRequest
{
    public string Title { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string? Barcode { get; init; }
    public bool IsActive { get; init; } = true;
    public bool IsSellable { get; init; } = true;
    public ItemType Type { get; init; } = ItemType.Goods;
    public string? PrimaryUnitId { get; init; }
    public string? SecondaryUnitId { get; init; }
    public decimal? UnitsRatio { get; init; }
    public bool IsUnitRatioConstant { get; init; } = true;
    public decimal? Weight { get; init; }
    public decimal? Volume { get; init; }
    public decimal? ConsumerFee { get; init; }
    public bool IsTaxExempt { get; init; }
    public decimal? TaxRate { get; init; }
    public decimal? DutyRate { get; init; }
    public bool BrokerSellable { get; init; } = true;
    public string? SaleGroupId { get; init; }
    public string? CodingGroupId { get; init; }
    public string? PurchaseGroupId { get; init; }

    public CreateItemCommand ToCommand() => new(
        Title,
        Code,
        Barcode,
        IsActive,
        IsSellable,
        Type,
        PrimaryUnitId,
        SecondaryUnitId,
        UnitsRatio,
        IsUnitRatioConstant,
        Weight,
        Volume,
        ConsumerFee,
        IsTaxExempt,
        TaxRate,
        DutyRate,
        BrokerSellable,
        SaleGroupId,
        CodingGroupId,
        PurchaseGroupId);
}
