using CatalogService.Application.Features.Items.Dtos;
using CatalogService.Application.Features.Units.Mappers;
using CatalogService.Domain.Entities;
using System.Collections.Generic;

namespace CatalogService.Application.Features.Items.Mappers;

public static class ItemMapper
{
    public static ItemDto ToDto(Item item)
    {
        return new ItemDto(
            item.Id,
            item.Code,
            item.Barcode,
            item.Title,
            item.IsActive,
            item.IsSellable,
            item.Type,
            null,
            null,
            item.UnitsRatio,
            item.IsUnitRatioConstant,
            item.Weight,
            item.Volume,
            item.ConsumerFee,
            item.TotalInventory,
            item.IsTaxExempt,
            item.TaxRate,
            item.DutyRate,
            item.BrokerSellable,
            item.SaleGroupId,
            item.CodingGroupId,
            item.PurchaseGroupId);
    }

    public static ItemDto ToDto(Item item, IReadOnlyDictionary<string, Unit> unitsById)
    {
        var primaryUnit = item.PrimaryUnitId != null && unitsById.TryGetValue(item.PrimaryUnitId, out var pu)
            ? UnitMapper.ToDto(pu)
            : null;

        var secondaryUnit = item.SecondaryUnitId != null && unitsById.TryGetValue(item.SecondaryUnitId, out var su)
            ? UnitMapper.ToDto(su)
            : null;

        return new ItemDto(
            item.Id,
            item.Code,
            item.Barcode,
            item.Title,
            item.IsActive,
            item.IsSellable,
            item.Type,
            primaryUnit,
            secondaryUnit,
            item.UnitsRatio,
            item.IsUnitRatioConstant,
            item.Weight,
            item.Volume,
            item.ConsumerFee,
            item.TotalInventory,
            item.IsTaxExempt,
            item.TaxRate,
            item.DutyRate,
            item.BrokerSellable,
            item.SaleGroupId,
            item.CodingGroupId,
            item.PurchaseGroupId);
    }
}
