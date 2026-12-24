using System;
using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.Sepidar.Helpers;
using CatalogService.Infrastructure.Sepidar.Models;
using ErrorHandling.Core.Exceptions;

namespace CatalogService.Infrastructure.Sepidar.Mappers;

internal static class ItemMapper
{
    public static Item ToDomain(SepidarItemResponse response)
        => new()
        {
            Id = SepidarBusinessId.Item(response.ItemID),
            Code = response.Code ?? string.Empty,
            Barcode = string.IsNullOrWhiteSpace(response.Barcode) ? null : response.Barcode,
            Title = response.Title,
            IsActive = response.IsActive,
            IsSellable = response.IsSellable,
            Type = MapType(response.Type),
            PrimaryUnitId = response.UnitRef.HasValue ? SepidarBusinessId.Unit(response.UnitRef.Value) : null,
            SecondaryUnitId = response.SecondaryUnitRef.HasValue ? SepidarBusinessId.Unit(response.SecondaryUnitRef.Value) : null,
            UnitsRatio = response.UnitsRatio,
            IsUnitRatioConstant = response.IsUnitRatioConstant,
            Weight = response.Weight,
            Volume = response.Volume,
            ConsumerFee = response.ConsumerFee,
            TotalInventory = response.TotalInventory,
            IsTaxExempt = response.IsTaxExempt,
            TaxRate = response.TaxRate,
            DutyRate = response.DutyRate,
            BrokerSellable = response.BrokerSellable,
            SaleGroupId = response.SaleGroupRef.HasValue ? SepidarBusinessId.CustomerCategory(response.SaleGroupRef.Value) : null,
            CodingGroupId = response.CodingGroupRef.HasValue ? SepidarBusinessId.CustomerCategory(response.CodingGroupRef.Value) : null,
            PurchaseGroupId = response.PurchaseGroupRef.HasValue ? SepidarBusinessId.CustomerCategory(response.PurchaseGroupRef.Value) : null
        };

    private static ItemType MapType(int value)
    {
        if (Enum.IsDefined(typeof(ItemType), value))
        {
            return (ItemType)value;
        }

        throw new ExternalServiceException($"Unknown item type value '{value}' received from Sepidar.");
    }
}
