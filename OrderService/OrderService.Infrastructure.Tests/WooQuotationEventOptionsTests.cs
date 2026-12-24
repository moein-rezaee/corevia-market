using OrderService.Domain.Options;
using Xunit;

namespace OrderService.Infrastructure.Tests;

public sealed class WooQuotationEventOptionsTests
{
	[Fact]
	public void Defaults_AreDisabled_SoExistingCustomersSeeNoNewBehavior()
	{
		var options = new WooQuotationEventOptions();

		Assert.False(options.Enabled);
		Assert.Equal(30, options.PollIntervalSeconds);
		Assert.Equal(20, options.BatchSize);
		Assert.Equal(120, options.ReconciliationIntervalSeconds);
		Assert.Equal(3, options.ReconciliationGraceMinutes);
		Assert.Equal(24, options.ReconciliationLookbackHours);
		Assert.Equal("GATEWAY", options.GatewayMarkerKey);
	}
}
