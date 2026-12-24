using System.Net.Http.Json;
using ErrorHandling.Core.Exceptions;
using InvoiceService.Domain.Ports;
using Microsoft.Extensions.Logging;

namespace InvoiceService.Infrastructure.ServiceClients;

internal sealed class CatalogServiceClient : ICatalogServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CatalogServiceClient> _logger;

    public CatalogServiceClient(
        HttpClient httpClient,
        ILogger<CatalogServiceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<ItemCurrentPriceDto>> GetCurrentPricesAsync(
        IEnumerable<string> itemIds,
        CancellationToken cancellationToken = default)
    {
        var itemIdList = itemIds.ToList();
        if (!itemIdList.Any())
        {
            return Array.Empty<ItemCurrentPriceDto>();
        }

        try
        {
            _logger.LogDebug("Fetching current prices for {ItemCount} items from CatalogService", itemIdList.Count);

            // Fetch prices using Price/Paged endpoint with itemId filter
            var result = new List<ItemCurrentPriceDto>();

            // Batch requests to avoid too many IDs in a single request
            const int batchSize = 50;
            for (var i = 0; i < itemIdList.Count; i += batchSize)
            {
                var batch = itemIdList.Skip(i).Take(batchSize).ToList();
                
                foreach (var itemId in batch)
                {
                    try
                    {
                        var response = await _httpClient.GetFromJsonAsync<PagedPriceResponse>(
                            $"/v1/api/Price/Paged?itemId={itemId}&pageNumber=1&pageSize=1&sortBy=Fee&sortDirection=Desc",
                            cancellationToken).ConfigureAwait(false);

                        if (response?.Items != null && response.Items.Any())
                        {
                            var firstPrice = response.Items.First();
                            var itemTitle = firstPrice.Item?.Title;
                            result.Add(new ItemCurrentPriceDto(itemId, itemTitle, firstPrice.Fee));
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to fetch price for item {ItemId}, skipping", itemId);
                        // Continue with other items
                    }
                }
            }

            _logger.LogInformation("Successfully fetched {Count} prices from CatalogService", result.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch current prices from CatalogService");
            throw new ExternalServiceException("Failed to fetch prices from CatalogService", innerException: ex);
        }
    }

    private sealed record PagedPriceResponse(
        IReadOnlyCollection<PriceItemDto> Items,
        int PageNumber,
        int PageSize,
        int TotalCount);

    private sealed record PriceItemDto(
        string Id,
        ItemInfo? Item,
        decimal Fee);

    private sealed record ItemInfo(string Title);
}
