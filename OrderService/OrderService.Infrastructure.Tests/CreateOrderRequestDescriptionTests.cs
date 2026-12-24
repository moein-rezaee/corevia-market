using System.Text.Json;
using OrderService.Api.Contracts.Orders;
using Xunit;

namespace OrderService.Infrastructure.Tests;

public sealed class CreateOrderRequestDescriptionTests
{
	private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

	[Theory]
	[InlineData("{\"description\":\"PAYMENT_CAPTURED:1 | GATEWAY:gateway\"}", "PAYMENT_CAPTURED:1 | GATEWAY:gateway")]
	[InlineData("{\"notes\":\"PAYMENT_CAPTURED:1 | GATEWAY:gateway\"}", "PAYMENT_CAPTURED:1 | GATEWAY:gateway")]
	public void ToCommand_PreservesCanonicalAndLegacyDescriptionFields(string json, string expected)
	{
		var request = JsonSerializer.Deserialize<CreateOrderRequest>(json, WebJson)!;

		var command = request.ToCommand("sync-client", null);

		Assert.Equal(expected, command.Description);
	}

	[Fact]
	public void ToCommand_PrefersDescription_WhenBothCanonicalAndLegacyFieldsArePresent()
	{
		var request = JsonSerializer.Deserialize<CreateOrderRequest>(
			"{\"description\":\"canonical\",\"notes\":\"legacy\"}", WebJson)!;

		Assert.Equal("canonical", request.ToCommand("sync-client", null).Description);
	}
}
