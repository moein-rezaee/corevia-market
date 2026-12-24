using BusinessIdExtension.Core;
using OrderService.Infrastructure.SepidarDB.Repositories;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;
using Xunit;

namespace OrderService.Infrastructure.Tests;

public sealed class SepidarDbOrderQuotationSaleTypeTests
{
	[Fact]
	public void ConfiguredCustomerSaleTypeOverridesRequestSaleType()
	{
		var configuredType200 = BusinessIdGenerator.ToBusinessId(
			ProviderNames.Sepidar,
			SepidarEntityNames.SaleType,
			2);
		var requestType100 = BusinessIdGenerator.ToBusinessId(
			ProviderNames.Sepidar,
			SepidarEntityNames.SaleType,
			1);

		var result = SepidarDbOrderRepository.ResolveQuotationSaleTypeProviderId(
			configuredType200,
			requestType100,
			defaultSaleTypeProviderId: 1);

		Assert.Equal(2, result);
	}

	[Fact]
	public void MissingCustomerSettingUsesRequestSaleType()
	{
		var requestType = BusinessIdGenerator.ToBusinessId(
			ProviderNames.Sepidar,
			SepidarEntityNames.SaleType,
			1);

		var result = SepidarDbOrderRepository.ResolveQuotationSaleTypeProviderId(
			configuredSaleTypeBusinessId: null,
			requestSaleTypeBusinessId: requestType,
			defaultSaleTypeProviderId: 2);

		Assert.Equal(1, result);
	}

	[Fact]
	public void MissingCustomerAndRequestTypesUseProviderDefault()
	{
		var result = SepidarDbOrderRepository.ResolveQuotationSaleTypeProviderId(
			configuredSaleTypeBusinessId: null,
			requestSaleTypeBusinessId: null,
			defaultSaleTypeProviderId: 2);

		Assert.Equal(2, result);
	}

	[Fact]
	public void InvalidConfiguredSaleTypeFailsInsteadOfSilentlyUsingAnotherType()
	{
		var exception = Assert.Throws<InvalidOperationException>(
			() => SepidarDbOrderRepository.ResolveQuotationSaleTypeProviderId(
				Guid.NewGuid().ToString(),
				requestSaleTypeBusinessId: null,
				defaultSaleTypeProviderId: 1));

		Assert.Contains("QuotationSaleTypeId", exception.Message);
	}
}
