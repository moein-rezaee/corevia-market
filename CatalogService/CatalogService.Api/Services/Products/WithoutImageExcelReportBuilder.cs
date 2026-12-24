using System.Security;
using System.Text;
using CatalogService.Application.Features.Products.Dtos;

namespace CatalogService.Api.Services.Products;

internal static class WithoutImageExcelReportBuilder
{
    public static byte[] BuildWorkbook(IReadOnlyCollection<ProductWithoutImageRowDto> rows)
    {
        var builder = new StringBuilder();
        builder.AppendLine("<?xml version=\"1.0\"?>");
        builder.AppendLine("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\"");
        builder.AppendLine(" xmlns:o=\"urn:schemas-microsoft-com:office:office\"");
        builder.AppendLine(" xmlns:x=\"urn:schemas-microsoft-com:office:excel\"");
        builder.AppendLine(" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");
        builder.AppendLine(" <Worksheet ss:Name=\"ProductsWithoutImage\">");
        builder.AppendLine("  <Table>");
        AppendRow(builder, "Product Name", "Product Code", "Stock Quantity", "Image Count");

        foreach (var row in rows)
        {
            AppendRow(
                builder,
                row.Title,
                row.Code,
                row.Stock.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture),
                row.ImageCount.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        builder.AppendLine("  </Table>");
        builder.AppendLine(" </Worksheet>");
        builder.AppendLine("</Workbook>");

        return Encoding.UTF8.GetBytes(builder.ToString());
    }

    private static void AppendRow(StringBuilder builder, params string[] values)
    {
        builder.AppendLine("   <Row>");
        foreach (var value in values)
        {
            builder.Append("    <Cell><Data ss:Type=\"String\">");
            builder.Append(SecurityElement.Escape(value) ?? string.Empty);
            builder.AppendLine("</Data></Cell>");
        }

        builder.AppendLine("   </Row>");
    }
}
