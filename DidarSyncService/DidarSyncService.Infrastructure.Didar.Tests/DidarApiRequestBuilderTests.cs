using System.Text.Json;
using DidarSyncService.Application.Options;
using Xunit;

namespace DidarSyncService.Infrastructure.Didar.Tests;

public sealed class DidarApiRequestBuilderTests
{
    [Fact]
    public void Create_appends_api_key_to_query_string()
    {
        var options = new DidarApiOptions
        {
            ApiKey = " secret/key ",
            ApiKeyQueryName = "apikey"
        };

        using var request = DidarApiRequestBuilder.Create(options, HttpMethod.Get, "api/product/search?foo=bar");

        Assert.Equal("api/product/search?foo=bar&apikey=secret%2Fkey", request.RequestUri?.ToString());
        Assert.False(request.Headers.Contains("Authorization"));
    }

    [Fact]
    public void BuildSearchPayload_uses_configured_field_names()
    {
        var options = new DidarApiOptions
        {
            SearchFromField = "from",
            SearchLimitField = "limit",
            SearchCriteriaField = "criteria"
        };

        var payload = DidarApiRequestBuilder.BuildSearchPayload(options, 20, 10, new { Code = "sku-1" });
        var json = JsonSerializer.Serialize(payload);

        using var document = JsonDocument.Parse(json);
        Assert.Equal(20, document.RootElement.GetProperty("from").GetInt32());
        Assert.Equal(10, document.RootElement.GetProperty("limit").GetInt32());
        Assert.Equal("sku-1", document.RootElement.GetProperty("criteria").GetProperty("Code").GetString());
    }
}
