using CatalogService.Domain.Entities;
using CatalogService.Application.Features.Units.Dtos;

namespace CatalogService.Application.Features.Items.Dtos;

public sealed record ItemDto(
    string Id,
    string Code,
    string? Barcode,
    string Title,
    bool IsActive,
    bool IsSellable,
    ItemType Type,
    UnitDto? PrimaryUnit,
    UnitDto? SecondaryUnit,
    decimal? UnitsRatio,
    bool IsUnitRatioConstant,
    decimal? Weight,
    decimal? Volume,
    decimal? ConsumerFee,
    decimal TotalInventory,
    bool IsTaxExempt,
    decimal? TaxRate,
    decimal? DutyRate,
    bool BrokerSellable,
    string? SaleGroupId,
    string? CodingGroupId,
    string? PurchaseGroupId);
