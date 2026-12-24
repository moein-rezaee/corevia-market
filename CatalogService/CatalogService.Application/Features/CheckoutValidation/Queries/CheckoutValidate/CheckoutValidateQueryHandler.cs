using CatalogService.Application.Common.Configuration;
using CatalogService.Application.Features.CheckoutValidation.Dtos;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CatalogService.Application.Features.CheckoutValidation.Queries.CheckoutValidate;

public sealed class CheckoutValidateQueryHandler : IRequestHandler<CheckoutValidateQuery, CheckoutValidateResponse>
{
    private readonly IItemRepository _itemRepository;
    private readonly IPriceRepository _priceRepository;
    private readonly IStockRepository _stockRepository;
    private readonly IOptions<ProductVisibilityOptions> _visibilityOptions;
    private readonly IOptions<CheckoutValidationOptions> _checkoutValidationOptions;
    private readonly ILogger<CheckoutValidateQueryHandler> _logger;

    public CheckoutValidateQueryHandler(
        IItemRepository itemRepository,
        IPriceRepository priceRepository,
        IStockRepository stockRepository,
        IOptions<ProductVisibilityOptions> visibilityOptions,
        IOptions<CheckoutValidationOptions> checkoutValidationOptions,
        ILogger<CheckoutValidateQueryHandler> logger)
    {
        _itemRepository = itemRepository;
        _priceRepository = priceRepository;
        _stockRepository = stockRepository;
        _visibilityOptions = visibilityOptions;
        _checkoutValidationOptions = checkoutValidationOptions;
        _logger = logger;
    }

    public async Task<CheckoutValidateResponse> Handle(CheckoutValidateQuery request, CancellationToken cancellationToken)
    {
        var response = new CheckoutValidateResponse { IsValid = true };

        try
        {
            CatalogValidationData validationData;
            try
            {
                using var liveCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                liveCancellation.CancelAfter(TimeSpan.FromSeconds(Math.Max(
                    1,
                    _checkoutValidationOptions.Value.LiveTimeoutSeconds)));

                // Prefer a provider-authoritative read immediately before order/payment creation.
                validationData = await LoadValidationDataAsync(
                        useLiveProvider: true,
                        cancellationToken: liveCancellation.Token)
                    .ConfigureAwait(false);
            }
            catch (Exception liveException) when (!cancellationToken.IsCancellationRequested)
            {
                // Sepidar occasionally stalls while Catalog's CT/snapshot cache is healthy.
                // Fall back to that bounded snapshot instead of forcing the customer to retry
                // the same checkout until one full-list provider read happens to complete.
                _logger.LogWarning(
                    liveException,
                    "Live Sepidar checkout validation failed; using the bounded Catalog snapshot.");
                validationData = await LoadValidationDataAsync(
                        useLiveProvider: false,
                        cancellationToken: cancellationToken)
                    .ConfigureAwait(false);
            }

            var items = validationData.Items.ToDictionary(item => item.Id, StringComparer.OrdinalIgnoreCase);
            var prices = validationData.Prices;
            var availabilityThreshold = Math.Max(0m, _visibilityOptions.Value.MinimumStock);
            var stockId = validationData.Stocks.Where(stock => stock.IsActive)
                .OrderBy(stock => stock.Code)
                .Select(stock => stock.Id)
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(stockId))
            {
                response.IsValid = false;
                response.Errors.Add("No active stock found for checkout.");
            }

            foreach (var requestItem in request.Items)
            {
                if (!items.TryGetValue(requestItem.ItemId.ToString(), out var item) || !item.IsActive || !item.IsSellable)
                {
                    AddUnavailableItem(response, requestItem, stockId, 0);
                    continue;
                }

                var price = prices.Where(value =>
                        string.Equals(value.ItemId, item.Id, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(value.SaleTypeId, requestItem.SaleTypeId, StringComparison.OrdinalIgnoreCase) &&
                        (string.IsNullOrWhiteSpace(requestItem.UnitId) ||
                         string.Equals(value.UnitId, requestItem.UnitId, StringComparison.OrdinalIgnoreCase)))
                    .OrderByDescending(value => value.Fee)
                    .FirstOrDefault();

                var availableQty = Math.Max(0, (int)item.TotalInventory);
                var hasCheckoutPrice = price is not null && price.Fee > 0 && !string.IsNullOrWhiteSpace(price.CurrencyId);
                var isAvailable = !string.IsNullOrWhiteSpace(stockId) &&
                                  availableQty >= availabilityThreshold &&
                                  availableQty >= requestItem.RequestedQty &&
                                  hasCheckoutPrice;

                if (!isAvailable)
                {
                    response.IsValid = false;
                    response.Errors.Add($"Item {requestItem.ItemId}: requested {requestItem.RequestedQty}, available {availableQty}");
                }

                var unitPrice = price?.Fee ?? 0;
                var taxRate = item.TaxRate ?? 0;
                var taxAmount = unitPrice * taxRate * requestItem.RequestedQty;
                response.Items.Add(new CheckoutValidateItemResult
                {
                    ItemId = requestItem.ItemId,
                    StockId = stockId,
                    RequestedQty = requestItem.RequestedQty,
                    AvailableQty = availableQty,
                    UnitPrice = unitPrice,
                    TaxRate = taxRate,
                    TaxAmount = taxAmount,
                    TotalPrice = (unitPrice * requestItem.RequestedQty) + taxAmount,
                    IsAvailable = isAvailable,
                    CurrencyId = price?.CurrencyId
                });
            }
        }
        catch (Exception ex)
        {
            // An empty result makes Basket treat this as a transient catalog outage
            // and stop before creating an order or starting a payment.
            response.IsValid = false;
            response.Items.Clear();
            response.Errors.Add("Live Sepidar checkout validation is unavailable.");
            _logger.LogWarning(ex, "Live Sepidar checkout validation failed");
        }

        _logger.LogDebug("Live CheckoutValidate completed for {ItemCount} items - IsValid: {IsValid}",
            request.Items.Count, response.IsValid);
        return response;
    }

    private async Task<CatalogValidationData> LoadValidationDataAsync(
        bool useLiveProvider,
        CancellationToken cancellationToken)
    {
        var itemsTask = useLiveProvider
            ? _itemRepository.GetAllLiveAsync(cancellationToken)
            : _itemRepository.GetAllAsync(stockId: null, applyCurrentFiscalYear: false, cancellationToken);
        var pricesTask = useLiveProvider
            ? _priceRepository.GetAllLiveAsync(cancellationToken)
            : _priceRepository.GetAllAsync(applyCurrentFiscalYear: false, cancellationToken);
        var stocksTask = useLiveProvider
            ? _stockRepository.GetAllLiveAsync(cancellationToken)
            : _stockRepository.GetAllAsync(cancellationToken);

        await Task.WhenAll(itemsTask, pricesTask, stocksTask).ConfigureAwait(false);
        return new CatalogValidationData(itemsTask.Result, pricesTask.Result, stocksTask.Result);
    }

    private static void AddUnavailableItem(
        CheckoutValidateResponse response,
        CheckoutValidateItemRequest requestItem,
        string? stockId,
        int availableQty)
    {
        response.IsValid = false;
        response.Errors.Add($"Item {requestItem.ItemId}: requested {requestItem.RequestedQty}, available {availableQty}");
        response.Items.Add(new CheckoutValidateItemResult
        {
            ItemId = requestItem.ItemId,
            StockId = stockId,
            RequestedQty = requestItem.RequestedQty,
            AvailableQty = availableQty,
            IsAvailable = false
        });
    }

    private sealed record CatalogValidationData(
        IReadOnlyCollection<Item> Items,
        IReadOnlyCollection<Price> Prices,
        IReadOnlyCollection<Stock> Stocks);
}
