using System.Text.Json;
using Xunit;

namespace DidarSyncService.Infrastructure.Didar.Tests;

public sealed class DidarApiEnvelopeParserTests
{
    [Fact]
    public void ParseSearch_reads_response_list_and_total_count()
    {
        using var envelope = DidarApiEnvelopeParser.ParseSearch("""
        {
          "Response": {
            "TotalCount": "2",
            "List": [
              { "Id": "p-1", "Code": "sku-1" },
              { "Id": "p-2", "Code": "sku-2" }
            ]
          }
        }
        """);

        Assert.Equal(2, envelope.TotalCount);
        Assert.Equal(JsonValueKind.Array, envelope.List.ValueKind);
        Assert.Equal(2, envelope.List.GetArrayLength());
        Assert.Equal("p-1", envelope.List[0].GetProperty("Id").GetString());
    }

    [Fact]
    public void ParseSearch_accepts_response_array()
    {
        using var envelope = DidarApiEnvelopeParser.ParseSearch("""
        {
          "Response": [
            { "Id": "p-1", "Code": "sku-1" }
          ]
        }
        """);

        Assert.Null(envelope.TotalCount);
        Assert.Equal(JsonValueKind.Array, envelope.List.ValueKind);
        Assert.Single(envelope.List.EnumerateArray());
        Assert.Equal("p-1", envelope.List[0].GetProperty("Id").GetString());
    }

    [Fact]
    public void ParseSearch_accepts_lowercase_response_and_items_fallback()
    {
        using var envelope = DidarApiEnvelopeParser.ParseSearch("""
        {
          "response": {
            "totalCount": 1,
            "items": [
              { "Id": "deal-1" }
            ]
          }
        }
        """);

        Assert.Equal(1, envelope.TotalCount);
        Assert.Equal("deal-1", envelope.List[0].GetProperty("Id").GetString());
    }
}
