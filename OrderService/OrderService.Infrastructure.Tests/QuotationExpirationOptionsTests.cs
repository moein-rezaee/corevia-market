using OrderService.Infrastructure.SepidarDB;
using Xunit;

namespace OrderService.Infrastructure.Tests;

public sealed class QuotationExpirationOptionsTests
{
	[Fact]
	public void QuotationExpirationDays_DefaultsToHistoricalThirtyDays()
	{
		Assert.Equal(30, new SepidarDbOptions().QuotationExpirationDays);
	}
}
