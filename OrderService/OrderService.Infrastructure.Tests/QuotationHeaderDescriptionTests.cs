using OrderService.Infrastructure.SepidarDB.Helpers;
using OrderService.Infrastructure.SepidarDB.Models;
using Xunit;

namespace OrderService.Infrastructure.Tests;

public sealed class QuotationHeaderDescriptionTests
{
	[Fact]
	public void ComposeFirstItem_HeaderOnly_StoresHeaderAsLineDescription()
	{
		var result = QuotationHeaderDescription.ComposeFirstItem("GATEWAY:saman PAYMENT_CAPTURED:1", null);

		Assert.Equal("GATEWAY:saman PAYMENT_CAPTURED:1", result);
	}

	[Fact]
	public void ComposeFirstItem_HeaderAndLineText_PutsMarkersFirst()
	{
		var result = QuotationHeaderDescription.ComposeFirstItem("GATEWAY:saman", "product text");

		Assert.Equal("GATEWAY:saman | product text", result);
	}

	[Fact]
	public void ComposeFirstItem_NoHeader_KeepsLineDescriptionUnchanged()
	{
		Assert.Equal("product text", QuotationHeaderDescription.ComposeFirstItem(null, "product text"));
		Assert.Null(QuotationHeaderDescription.ComposeFirstItem(null, null));
		Assert.Null(QuotationHeaderDescription.ComposeFirstItem("  ", null));
	}

	[Fact]
	public void ComposeFirstItem_LongText_IsBoundedAndKeepsLeadingMarkers()
	{
		var header = "GATEWAY:saman " + new string('x', 400);

		var result = QuotationHeaderDescription.ComposeFirstItem(header, "tail");

		Assert.Equal(QuotationHeaderDescription.MaxLength, result!.Length);
		Assert.StartsWith("GATEWAY:saman ", result);
	}

	[Fact]
	public void FromFirstItem_ReadsLowestRowId()
	{
		var items = new[]
		{
			new QuotationItemEntity { RowId = 2, Description = "second" },
			new QuotationItemEntity { RowId = 1, Description = "GATEWAY:saman" }
		};

		Assert.Equal("GATEWAY:saman", QuotationHeaderDescription.FromFirstItem(items));
		Assert.Null(QuotationHeaderDescription.FromFirstItem(null));
		Assert.Null(QuotationHeaderDescription.FromFirstItem(Array.Empty<QuotationItemEntity>()));
	}
}
