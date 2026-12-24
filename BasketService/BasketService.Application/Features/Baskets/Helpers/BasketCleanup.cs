using System.Linq;
using BasketService.Domain.Entities;

namespace BasketService.Application.Features.Baskets.Helpers;

internal static class BasketCleanup
{
    public sealed record DuplicateBasketItemGroup(
        Guid ItemId,
        Guid? SaleTypeId,
        Guid? UnitId,
        int Count,
        decimal TotalQuantity);

    public static bool RemoveInvalidItems(Basket basket)
    {
        if (basket.Items.Count == 0)
        {
            return false;
        }

        var invalidItems = basket.Items
            .Where(item => item.ItemId == Guid.Empty || item.Quantity <= 0)
            .ToList();

        if (invalidItems.Count == 0)
        {
            return false;
        }

        foreach (var invalidItem in invalidItems)
        {
            basket.Items.Remove(invalidItem);
        }

        return true;
    }

    public static IReadOnlyCollection<DuplicateBasketItemGroup> FindDuplicateGroups(Basket basket)
    {
        return basket.Items
            .Where(item => item.ItemId != Guid.Empty && item.Quantity > 0)
            .GroupBy(item => new { item.ItemId, item.SaleTypeId, item.UnitId })
            .Where(g => g.Count() > 1)
            .Select(g => new DuplicateBasketItemGroup(
                g.Key.ItemId,
                g.Key.SaleTypeId,
                g.Key.UnitId,
                g.Count(),
                g.Sum(x => x.Quantity)))
            .ToArray();
    }

    public static bool MergeDuplicateItems(Basket basket)
    {
        if (basket.Items.Count <= 1)
        {
            return false;
        }

        var duplicateGroups = basket.Items
            .Where(item => item.ItemId != Guid.Empty && item.Quantity > 0)
            .GroupBy(item => new { item.ItemId, item.SaleTypeId, item.UnitId })
            .Where(g => g.Count() > 1)
            .ToList();

        if (duplicateGroups.Count == 0)
        {
            return false;
        }

        foreach (var group in duplicateGroups)
        {
            var ordered = group
                .OrderBy(x => x.Id)
                .ToList();

            var keeper = ordered[0];
            var totalQuantity = ordered.Sum(x => x.Quantity);
            keeper.Quantity = totalQuantity;
            keeper.NetPrice = keeper.UnitPrice.HasValue ? keeper.UnitPrice.Value * totalQuantity : null;

            for (var i = 1; i < ordered.Count; i++)
            {
                basket.Items.Remove(ordered[i]);
            }
        }

        return true;
    }
}
