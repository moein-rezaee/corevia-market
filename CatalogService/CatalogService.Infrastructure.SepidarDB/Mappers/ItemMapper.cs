using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.SepidarDB.Helpers;
using CatalogService.Infrastructure.SepidarDB.Models;

namespace CatalogService.Infrastructure.SepidarDB.Mappers;

internal static class ItemMapper
{
	public static Item ToDomain(ItemEntity entity)
	{
		return new Item
		{
			Id = SepidarBusinessId.Item(entity.ItemId),
			Code = entity.Code,
			Barcode = entity.BarCode,
			Title = entity.Title,
			IsActive = entity.IsActive,
			IsSellable = entity.Sellable,
			Type = MapItemType(entity.Type),
			PrimaryUnitId = entity.UnitRef.HasValue ? SepidarBusinessId.Unit(entity.UnitRef.Value) : null,
			SecondaryUnitId = entity.SecondaryUnitRef.HasValue ? SepidarBusinessId.Unit(entity.SecondaryUnitRef.Value) : null,
			UnitsRatio = entity.UnitsRatio.HasValue ? (decimal)entity.UnitsRatio.Value : null,
			IsUnitRatioConstant = entity.IsUnitRatioConstant,
			Weight = entity.Weight,
			Volume = entity.Volume,
			ConsumerFee = null, // ConsumerFee column does not exist in INV.Item table
			TotalInventory = 0, // Resolved from INV.ItemStockSummary in SepidarDbItemRepository
			IsTaxExempt = entity.TaxExempt,
			TaxRate = entity.TaxRate,
			DutyRate = entity.DutyRate,
			BrokerSellable = entity.Sellable,
			SaleGroupId = entity.SaleGroupRef.HasValue ? SepidarBusinessId.Category(entity.SaleGroupRef.Value) : null,
			CodingGroupId = entity.CodingGroupRef.HasValue ? SepidarBusinessId.Category(entity.CodingGroupRef.Value) : null,
			PurchaseGroupId = entity.PurchaseGroupRef.HasValue ? SepidarBusinessId.Category(entity.PurchaseGroupRef.Value) : null
		};
	}

	private static ItemType MapItemType(int value)
	{
		return value switch
		{
			1 => ItemType.Goods,
			2 => ItemType.Service,
			3 => ItemType.Asset,
			_ => ItemType.Goods
		};
	}

	public static IReadOnlyCollection<Item> ToDomain(IEnumerable<ItemEntity> entities)
	{
		return entities.Select(ToDomain).ToArray();
	}
}
