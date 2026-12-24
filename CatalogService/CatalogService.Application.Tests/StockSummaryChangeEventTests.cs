using CatalogService.Contracts.Events;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Outbox;
using CatalogService.Infrastructure.CT;
using Corevia.Kit.CT.Abstractions;
using EventBus.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CatalogService.Application.Tests;

public sealed class StockSummaryChangeEventTests
{
    private sealed class RecordingEventBus : IEventBus
    {
        public List<object> Published { get; } = [];

        public Task<bool> PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
            where TEvent : IIntegrationEvent
        {
            Published.Add(@event!);
            return Task.FromResult(true);
        }

        public Task<int> PublishManyAsync<TEvent>(IEnumerable<TEvent> events, CancellationToken cancellationToken = default)
            where TEvent : IIntegrationEvent
        {
            foreach (var @event in events) Published.Add(@event!);
            return Task.FromResult(events.Count());
        }
    }

    private sealed class RecordingChangePublisher : IProductChangePublisher
    {
        public List<string> Codes { get; } = [];

        public Task PublishChangedAsync(IEnumerable<string> productCodes, CancellationToken cancellationToken)
        {
            Codes.AddRange(productCodes);
            return Task.CompletedTask;
        }
    }

    private sealed class NoMedia : IProductMediaResolver
    {
        public Task<IReadOnlyCollection<ProductMedia>?> GetCachedAsync(string productCode, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyCollection<ProductMedia>?>(Array.Empty<ProductMedia>());

        public Task<IReadOnlyCollection<ProductMedia>> ResolveAndCacheAsync(string productCode, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyCollection<ProductMedia>>(Array.Empty<ProductMedia>());
    }

    private static ChangeTrackingChange Change(int itemRef, decimal quantity) => new()
    {
        EntityType = "ItemStockSummary",
        EntityId = itemRef,
        Version = BitConverter.GetBytes(1L),
        Operation = ChangeTrackingOperation.Update,
        Data = new Dictionary<string, object?> { ["ItemRef"] = itemRef, ["Quantity"] = quantity }
    };

    private static (CatalogItemStockSummaryCTHandler Handler, RecordingEventBus Bus, RecordingChangePublisher Changes) NewHandler()
    {
        var bus = new RecordingEventBus();
        var changes = new RecordingChangePublisher();
        var handler = new CatalogItemStockSummaryCTHandler(
            bus, changes, new NoMedia(), new ConfigurationBuilder().Build(), NullLogger<CatalogItemStockSummaryCTHandler>.Instance,
            (itemRef, _) => Task.FromResult<(string Code, string Title, decimal Price)?>(($"CODE-{itemRef}", $"Item {itemRef}", 0m)));
        return (handler, bus, changes);
    }

    [Fact]
    public async Task A_product_selling_out_still_publishes_a_product_changed_event()
    {
        var (handler, bus, changes) = NewHandler();

        await handler.HandleChangesAsync([Change(7, 0m)]);

        Assert.Equal(["CODE-7"], changes.Codes);
        Assert.Empty(bus.Published.OfType<CatalogProductBecameAvailableIntegrationEvent>());
    }

    [Fact]
    public async Task A_positive_stock_publishes_changed_once_per_product_and_keeps_became_available()
    {
        var (handler, bus, changes) = NewHandler();

        await handler.HandleChangesAsync([Change(7, 5m), Change(7, 6m), Change(8, 1m)]);

        Assert.Equal(["CODE-7", "CODE-8"], changes.Codes.Order().ToArray());
        Assert.Equal(3, bus.Published.OfType<CatalogProductBecameAvailableIntegrationEvent>().Count());
    }

    [Fact]
    public async Task Without_the_outbox_the_publisher_publishes_the_event_directly()
    {
        var bus = new RecordingEventBus();
        var outbox = new ProductChangeOutbox(new ConfigurationBuilder().Build(), NullLogger<ProductChangeOutbox>.Instance);
        var publisher = new ProductChangePublisher(outbox, bus);

        await publisher.PublishChangedAsync(["A", "A", " B ", ""], CancellationToken.None);

        Assert.False(outbox.Enabled);
        Assert.Equal(["A", "B"], bus.Published.OfType<CatalogProductChangedIntegrationEvent>().Select(e => e.ProductCode).ToArray());
    }

    private static ChangeTrackingChange RowOf(string entityType, string itemColumn, int itemRef, ChangeTrackingOperation operation = ChangeTrackingOperation.Update) => new()
    {
        EntityType = entityType,
        EntityId = itemRef,
        Version = BitConverter.GetBytes(1L),
        Operation = operation,
        Data = new Dictionary<string, object?> { [itemColumn] = itemRef }
    };

    [Fact]
    public async Task A_price_change_announces_the_product_once()
    {
        var changes = new RecordingChangePublisher();
        var handler = new CatalogItemRefCTHandler(
            "PriceNoteItem", "ItemRef", changes, new ConfigurationBuilder().Build(), NullLogger<CatalogItemRefCTHandler>.Instance,
            (itemRef, _) => Task.FromResult<string?>($"CODE-{itemRef}"));

        var processed = await handler.HandleChangesAsync([RowOf("PriceNoteItem", "ItemRef", 3), RowOf("PriceNoteItem", "ItemRef", 3), RowOf("PriceNoteItem", "ItemRef", 4)]);

        Assert.Equal(3, processed);
        Assert.Equal(["CODE-3", "CODE-4"], changes.Codes.Order().ToArray());
    }

    [Fact]
    public async Task A_custom_stock_table_row_announces_its_product_through_the_configured_item_column()
    {
        var changes = new RecordingChangePublisher();
        var handler = new CatalogItemRefCTHandler(
            "StockSource", "ProductRef", changes, new ConfigurationBuilder().Build(), NullLogger<CatalogItemRefCTHandler>.Instance,
            (itemRef, _) => Task.FromResult<string?>($"CODE-{itemRef}"));

        await handler.HandleChangesAsync([RowOf("StockSource", "ProductRef", 9), RowOf("StockSource", "ItemRef", 10), RowOf("StockSource", "ProductRef", 11, ChangeTrackingOperation.Delete)]);

        Assert.Equal(["CODE-9"], changes.Codes.ToArray());
    }

    private static IConfiguration Settings(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.Key, v.Value))).Build();

    [Fact]
    public void A_configured_custom_stock_table_is_tracked_with_the_sepidar_primary_key_convention()
    {
        var stock = CatalogCTExtensions.ResolveStockSourceTracking(Settings(
            ("ServiceProvider:SepidarDb:StockSourceField", "PropertyAmount7"),
            ("ServiceProvider:SepidarDb:StockSourceTable", "INV.ItemPropertyAmount"),
            ("ServiceProvider:SepidarDb:StockSourceItemIdColumn", "ItemRef")));

        Assert.NotNull(stock);
        Assert.Equal(("INV", "ItemPropertyAmount", "ItemPropertyAmountID", "ItemRef"), (stock!.Schema, stock.Table, stock.PrimaryKey, stock.ItemIdColumn));
    }

    [Theory]
    [InlineData(null, "INV.ItemPropertyAmount", null)]
    [InlineData("PropertyAmount7", "INV.ItemStockSummary", null)]
    [InlineData("PropertyAmount7", "ItemPropertyAmount", null)]
    [InlineData("PropertyAmount7", "INV.Item;DROP TABLE x", null)]
    [InlineData("PropertyAmount7", "INV.ItemPropertyAmount", "false")]
    public void Stock_tracking_needs_a_configured_plain_custom_table_and_is_not_switched_off(string? field, string table, string? switchedOff)
    {
        var stock = CatalogCTExtensions.ResolveStockSourceTracking(Settings(
            ("ServiceProvider:SepidarDb:StockSourceField", field),
            ("ServiceProvider:SepidarDb:StockSourceTable", table),
            ("CT:EntityTypes:StockSource", switchedOff)));

        Assert.Null(stock);
    }
}
