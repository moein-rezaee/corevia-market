using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.Products;
using Xunit;

namespace CatalogService.Application.Tests;

public sealed class ProductCodeFilterTests
{
	private static Product P(string code) => new() { Id = code, Code = code, NormalizedCode = code };

	[Fact]
	public void A_code_returns_only_the_matching_product_not_the_first_page_of_the_catalog()
	{
		var all = new[] { P("10100007"), P("17100043"), P("17100044"), P("23400019") };

		var result = ProductCodeFilter.Apply(all, "17100043").ToArray();

		Assert.Single(result);
		Assert.Equal("17100043", result[0].Code);
	}

	[Fact]
	public void No_code_keeps_every_product()
	{
		var all = new[] { P("1"), P("2") };

		Assert.Equal(2, ProductCodeFilter.Apply(all, null).Count());
		Assert.Equal(2, ProductCodeFilter.Apply(all, "  ").Count());
	}

	[Fact]
	public void An_unknown_code_returns_nothing()
		=> Assert.Empty(ProductCodeFilter.Apply(new[] { P("10100007") }, "99999999"));
}
