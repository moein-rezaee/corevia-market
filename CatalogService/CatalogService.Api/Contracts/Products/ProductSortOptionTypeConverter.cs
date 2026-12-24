using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace CatalogService.Api.Contracts.Products;

internal sealed class ProductSortOptionTypeConverter : TypeConverter
{
    private static readonly Dictionary<string, ProductSortOption> Mapping = new(StringComparer.OrdinalIgnoreCase)
    {
        ["title"] = ProductSortOption.Title,
        ["code"] = ProductSortOption.Code,
        ["price.value"] = ProductSortOption.PriceValue,
        ["pricevalue"] = ProductSortOption.PriceValue,
        ["weight"] = ProductSortOption.Weight,
        ["volume"] = ProductSortOption.Volume,
        ["taxrate"] = ProductSortOption.TaxRate,
        ["tax_rate"] = ProductSortOption.TaxRate,
        ["duty"] = ProductSortOption.DutyRate,
        ["dutyrate"] = ProductSortOption.DutyRate,
        ["duty_rate"] = ProductSortOption.DutyRate,
        ["stock"] = ProductSortOption.Stock
    };

    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
    {
        return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
    }

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        if (value is string text)
        {
            var trimmed = text.Trim();
            if (Mapping.TryGetValue(trimmed, out var mapped))
            {
                return mapped;
            }

            if (Enum.TryParse<ProductSortOption>(trimmed, ignoreCase: true, out var parsed))
            {
                return parsed;
            }
        }

        return base.ConvertFrom(context, culture, value);
    }
}
