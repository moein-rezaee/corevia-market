using InvoiceService.Application.Common.Pagination;
using InvoiceService.Application.Features.Invoices.Dtos;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using InvoiceService.Domain.ValueObjects;
using MediatR;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace InvoiceService.Application.Features.Invoices.Queries.GetPurchaseAnalysis;

public sealed class GetPurchaseAnalysisQueryHandler : IRequestHandler<GetPurchaseAnalysisQuery, PagedResponse<PurchaseAnalysisDto>>
{
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly ICatalogServiceClient _catalogClient;
    private readonly ILogger<GetPurchaseAnalysisQueryHandler> _logger;

    public GetPurchaseAnalysisQueryHandler(
        IInvoiceRepository invoiceRepository,
        ICatalogServiceClient catalogClient,
        ILogger<GetPurchaseAnalysisQueryHandler> logger)
    {
        _invoiceRepository = invoiceRepository;
        _catalogClient = catalogClient;
        _logger = logger;
    }

    public async Task<PagedResponse<PurchaseAnalysisDto>> Handle(GetPurchaseAnalysisQuery request, CancellationToken cancellationToken)
    {
        try
        {
            // Calculate date range based on timeframe
            var now = DateTimeOffset.UtcNow;
            var toDate = new DateTimeOffset(
                now.Year, now.Month, now.Day, 23, 59, 59, 999, TimeSpan.Zero);
            var fromDate = request.Timeframe switch
            {
                TimeframeFilter.OneMonth => toDate.AddMonths(-1).Date,
                TimeframeFilter.ThreeMonths => toDate.AddMonths(-3).Date,
                TimeframeFilter.SixMonths => toDate.AddMonths(-6).Date,
                _ => toDate.AddMonths(-1).Date
            };

            _logger.LogDebug("Fetching invoices for customer {CustomerId} from {FromDate} to {ToDate}", 
                request.CustomerId, fromDate, toDate);

            // Page invoice summaries before loading item details. Loading every
            // invoice in the selected timeframe caused large N+1 bursts and made
            // small UI pages wait behind unrelated invoices.
            var (invoices, totalInvoicesCount) = await _invoiceRepository.GetPagedFromCacheAsync(
                request.CustomerId,
                orderId: null,
                isPaid: null, // Analyze all confirmed invoices (both paid and unpaid)
                fromDate,
                toDate,
                request.PageNumber,
                request.PageSize,
                cancellationToken).ConfigureAwait(false);

            if (!invoices.Any())
            {
                _logger.LogDebug("No invoices found for customer {CustomerId} in timeframe", request.CustomerId);
                return new PagedResponse<PurchaseAnalysisDto>(
                    Array.Empty<PurchaseAnalysisDto>(),
                    request.PageNumber,
                    request.PageSize,
                    totalInvoicesCount);
            }

            _logger.LogInformation("Found {InvoiceCount} invoices for customer {CustomerId}", invoices.Count, request.CustomerId);

            // Invoices from list cache often don't include Items.
            // Load missing details concurrently to avoid timeout on larger windows (e.g., 6 months).
            var invoicesWithItems = new ConcurrentBag<Invoice>(
                invoices.Where(i => i.Items.Any()));
            var missingItemsInvoices = invoices
                .Where(i => !i.Items.Any())
                .ToArray();

            var maxConcurrency = Math.Clamp(
                Environment.ProcessorCount * 2,
                min: 8,
                max: 32);
            using var gate = new SemaphoreSlim(maxConcurrency, maxConcurrency);

            var fetchTasks = missingItemsInvoices.Select(async invoice =>
            {
                await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    var fullInvoice = await _invoiceRepository.GetByIdAsync(invoice.Id, cancellationToken)
                        .ConfigureAwait(false);
                    if (fullInvoice is not null && fullInvoice.Items.Any())
                    {
                        invoicesWithItems.Add(fullInvoice);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to fetch invoice {InvoiceId} items for purchase analysis", invoice.Id);
                }
                finally
                {
                    gate.Release();
                }
            });

            await Task.WhenAll(fetchTasks).ConfigureAwait(false);

            _logger.LogInformation("Loaded items for {InvoiceWithItemsCount}/{TotalInvoiceCount} invoices", invoicesWithItems.Count, invoices.Count);

            // Extract invoice items with their purchase details for the current page.
            var purchaseItems = invoicesWithItems
                .SelectMany(invoice => invoice.Items.Select(item => new
                {
                    Invoice = invoice,
                    Item = item
                }))
                .Where(x => !string.IsNullOrWhiteSpace(x.Item.ItemId))
                .ToList();

            if (!purchaseItems.Any())
            {
                _logger.LogDebug("No items found in invoices for customer {CustomerId}", request.CustomerId);
                return new PagedResponse<PurchaseAnalysisDto>(
                    Array.Empty<PurchaseAnalysisDto>(),
                    request.PageNumber,
                    request.PageSize,
                    totalInvoicesCount);
            }

            // Get unique item IDs
            var itemIds = purchaseItems
                .Select(x => x.Item.ItemId!)
                .Distinct()
                .ToList();

            _logger.LogDebug("Fetching current prices for {ItemCount} items from CatalogService", itemIds.Count);

            // Fetch current prices from CatalogService.
            // If catalog is down/slow, keep analysis endpoint available with purchase prices.
            IReadOnlyCollection<ItemCurrentPriceDto> currentPrices;
            try
            {
                currentPrices = await _catalogClient.GetCurrentPricesAsync(itemIds, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "CatalogService unavailable for purchase analysis of customer {CustomerId}. Falling back to purchase prices.",
                    request.CustomerId);

                currentPrices = purchaseItems
                    .GroupBy(x => x.Item.ItemId!)
                    .Select(g => new ItemCurrentPriceDto(
                        g.Key,
                        g.Select(x => x.Item.ItemTitle).FirstOrDefault(t => !string.IsNullOrWhiteSpace(t)),
                        (decimal)g.First().Item.Fee))
                    .ToArray();
            }

            var pricesDict = currentPrices.ToDictionary(x => x.ItemId, x => (x.ItemTitle, x.CurrentPrice));

            // Build analysis DTOs
            var analysisList = purchaseItems
                .Where(x => pricesDict.ContainsKey(x.Item.ItemId!))
                .Select(x =>
                {
                    var purchasedPrice = (decimal)x.Item.Fee;
                    var (catalogItemTitle, currentPrice) = pricesDict[x.Item.ItemId!];
                    var priceChange = currentPrice - purchasedPrice;
                    var priceChangePercent = purchasedPrice != 0
                        ? (priceChange / purchasedPrice) * 100
                        : 0;

                    // Use catalog item title if available, fallback to invoice item title, then "بدون عنوان"
                    var itemTitle = !string.IsNullOrWhiteSpace(catalogItemTitle) 
                        ? catalogItemTitle 
                        : !string.IsNullOrWhiteSpace(x.Item.ItemTitle) 
                            ? x.Item.ItemTitle 
                            : "بدون عنوان";

                    return new PurchaseAnalysisDto(
                        x.Item.ItemId!,
                        itemTitle,
                        null, // ItemCode not available in invoice items
                        purchasedPrice,
                        currentPrice,
                        priceChange,
                        priceChangePercent,
                        x.Invoice.Date ?? DateTimeOffset.UtcNow,
                        x.Invoice.Id);
                })
                .OrderByDescending(x => Math.Abs(x.PriceChangePercent))
                .ToList();

            var totalCount = totalInvoicesCount > 0
                ? totalInvoicesCount
                : analysisList.Count;
            var pagedItems = analysisList.ToArray();

            _logger.LogInformation(
                "Purchase analysis completed for customer {CustomerId}: {TotalItems} items analyzed, {PagedItems} items in page {PageNumber}",
                request.CustomerId, totalCount, pagedItems.Length, request.PageNumber);

            return new PagedResponse<PurchaseAnalysisDto>(
                pagedItems,
                request.PageNumber,
                request.PageSize,
                totalCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Purchase analysis failed for customer {CustomerId}. Returning empty result to keep endpoint available.",
                request.CustomerId);

            return new PagedResponse<PurchaseAnalysisDto>(
                Array.Empty<PurchaseAnalysisDto>(),
                request.PageNumber,
                request.PageSize,
                0);
        }
    }
}
