namespace InvoiceService.Domain.Ports;

public sealed record ItemCurrentPriceDto(
    string ItemId,
    string? ItemTitle,
    decimal CurrentPrice);

public interface ICatalogServiceClient
{
    Task<IReadOnlyCollection<ItemCurrentPriceDto>> GetCurrentPricesAsync(
        IEnumerable<string> itemIds,
        CancellationToken cancellationToken = default);
}
