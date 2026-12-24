using OrderService.Domain.Entities;
using OrderService.Infrastructure.SepidarDB.Models;
using Xunit;

namespace OrderService.Infrastructure.Tests;

public sealed class QuotationPersistenceValuesTests
{
	[Fact]
	public void GetDocumentDate_RemovesTimeComponentThatBreaksSameDaySepidarEntry()
	{
		var localNow = new DateTime(2026, 7, 1, 23, 45, 12, DateTimeKind.Local);

		var result = QuotationPersistenceValues.GetDocumentDate(localNow);

		Assert.Equal(new DateTime(2026, 7, 1), result);
	}

	[Fact]
	public void GetAmounts_PopulatesEveryNetPriceComponentWithNonNullValues()
	{
		var item = new OrderItem
		{
			Quantity = 2,
			Fee = 1_000,
			Discount = 100,
			Addition = null,
			Tax = 200,
			Duty = null
		};

		var result = QuotationPersistenceValues.GetAmounts(item);

		Assert.Equal(2_000m, result.Price);
		Assert.Equal(100m, result.Discount);
		Assert.Equal(0m, result.Addition);
		Assert.Equal(200m, result.Tax);
		Assert.Equal(0m, result.Duty);
		Assert.Equal(2_100m, result.NetPrice);
	}
}
