using OrderService.Domain.Options;
using OrderService.Infrastructure.SepidarDB.Helpers;
using Xunit;

namespace OrderService.Infrastructure.Tests;

public sealed class QuotationCommissionBrokerPolicyTests
{
	[Fact]
	public void ShouldWrite_RequiresEnabledCustomerConfigurationAndWooGatewayMarker()
	{
		var options = new QuotationCommissionBrokerOptions
		{
			Enabled = true,
			BrokerPartyCode = "10007",
			SalePortionPercent = 100m
		};

		Assert.True(QuotationCommissionBrokerPolicy.ShouldWrite(
			options,
			"سفارش ووکامرس 123 GATEWAY:WC_Sep_Payment_Gateway",
			"GATEWAY"));
		Assert.True(QuotationCommissionBrokerPolicy.ShouldWrite(
			options,
			"PAYMENT_CAPTURED:0 | GATEWAY:WC_Sep_Payment_Gateway | سفارش ووکامرس 124",
			"GATEWAY"));

		options.Enabled = false;
		Assert.False(QuotationCommissionBrokerPolicy.ShouldWrite(
			options,
			"سفارش ووکامرس 123 GATEWAY:WC_Sep_Payment_Gateway",
			"GATEWAY"));

		options.Enabled = true;
		Assert.False(QuotationCommissionBrokerPolicy.ShouldWrite(options, "سفارش دستی", "GATEWAY"));
	}

	[Fact]
	public void ShouldWrite_WithoutTheMarkerRequirement_RegistersEveryQuotationWhileEnabled()
	{
		var options = new QuotationCommissionBrokerOptions
		{
			Enabled = true,
			BrokerPartyCode = "10007",
			RequireWooGatewayMarker = false
		};

		Assert.True(QuotationCommissionBrokerPolicy.ShouldWrite(options, "سفارش ووکامرس 123 درگاه پرداخت:WC_Sep_Payment_Gateway", "GATEWAY"));
		Assert.True(QuotationCommissionBrokerPolicy.ShouldWrite(options, null, "GATEWAY"));

		options.Enabled = false;
		Assert.False(QuotationCommissionBrokerPolicy.ShouldWrite(options, "x", "GATEWAY"));
	}

	[Theory]
	[InlineData("سفارش 123 GATEWAY:WC_Sep_Payment_Gateway", "GATEWAY", true)]
	[InlineData("GATEWAY:WC_Sep_Payment_Gateway", "GATEWAY", true)]
	[InlineData("سفارش 123 NOTGATEWAY:manual", "GATEWAY", false)]
	[InlineData("سفارش 123 GATEWAY:  ", "GATEWAY", false)]
	[InlineData("سفارش 123 GATEWAY", "GATEWAY", false)]
	[InlineData("سفارش 123 gateway:cash", "GATEWAY", true)]
	public void HasWooGatewayMarker_RecognizesOnlyAStandaloneNonEmptyMarker(
		string description,
		string markerKey,
		bool expected)
	{
		Assert.Equal(expected, QuotationCommissionBrokerPolicy.HasWooGatewayMarker(description, markerKey));
	}

	[Fact]
	public void Defaults_AreDisabledUntilCustomerEnablesTheFeature()
	{
		var options = new QuotationCommissionBrokerOptions();

		Assert.False(options.Enabled);
		Assert.Null(options.BrokerPartyCode);
		Assert.Equal(100m, options.SalePortionPercent);
	}
}
