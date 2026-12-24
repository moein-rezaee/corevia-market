using CatalogService.Infrastructure.Outbox;
using Corevia.Kit.CT.Abstractions;
using Corevia.Kit.CT.Core;
using Corevia.Kit.CT.Providers.SqlServer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.CT;

public static class CatalogCTExtensions
{
    public static IServiceCollection AddCatalogCT(this IServiceCollection services, IConfiguration configuration)
    {
        var priceTrackingEnabled = bool.TryParse(configuration["CT:EntityTypes:PriceNoteItem"], out var priceTracking) && priceTracking;

        // Stock: for a customer whose stock lives in a custom table (ServiceProvider:SepidarDb:StockSourceField is
        // configured, ItPaj: INV.ItemPropertyAmount.PropertyAmount7) that table is what changes when stock changes, so
        // it is tracked too - the setting that says where stock lives is the prerequisite.
        var stockSource = ResolveStockSourceTracking(configuration);
        var stockSourceTracking = stockSource is not null;
        services.AddCTExtension(configuration, registry =>
        {
            registry.Register(new ChangeTrackingEntityMapping
            {
                EntityType = "Item",
                Schema = "INV",
                Table = "Item",
                PrimaryKey = "ItemID"
            });
            registry.Register(new ChangeTrackingEntityMapping
            {
                EntityType = "ItemStockSummary",
                Schema = "INV",
                Table = "ItemStockSummary",
                PrimaryKey = "ItemStockSummaryID"
            });
            // Price tracking is opt-in per customer: registering the mapping makes the polling service enable
            // Change Tracking on SLS.PriceNoteItem in the customer's accounting database, and the kit treats an
            // entity type that is not configured as enabled - so the mapping exists only when explicitly turned on.
            if (stockSourceTracking)
            {
                registry.Register(new ChangeTrackingEntityMapping
                {
                    EntityType = "StockSource",
                    Schema = stockSource!.Schema,
                    Table = stockSource.Table,
                    PrimaryKey = stockSource.PrimaryKey
                });
            }

            if (priceTrackingEnabled)
            {
                registry.Register(new ChangeTrackingEntityMapping
                {
                    EntityType = "PriceNoteItem",
                    Schema = "SLS",
                    Table = "PriceNoteItem",
                    PrimaryKey = "PriceNoteItemID"
                });
            }
        });
        services.AddSqlServerCTProvider();
        services.AddCTHandler<CatalogItemCTHandler>();
        services.AddCTHandler<CatalogItemStockSummaryCTHandler>();
        if (priceTrackingEnabled)
            services.AddScoped<IChangeTrackingChangeHandler>(provider => new CatalogItemRefCTHandler(
                "PriceNoteItem", "ItemRef", provider.GetRequiredService<IProductChangePublisher>(), configuration,
                provider.GetRequiredService<ILogger<CatalogItemRefCTHandler>>()));
        if (stockSourceTracking)
            services.AddScoped<IChangeTrackingChangeHandler>(provider => new CatalogItemRefCTHandler(
                "StockSource", stockSource!.ItemIdColumn, provider.GetRequiredService<IProductChangePublisher>(), configuration,
                provider.GetRequiredService<ILogger<CatalogItemRefCTHandler>>()));

        // Durable delivery of product-changed events and detection of Change Tracking feed gaps.
        services.AddSingleton<ProductChangeOutbox>();
        services.AddSingleton<CtPollGapMonitor>();
        services.AddScoped<IProductChangePublisher, ProductChangePublisher>();
        services.AddHostedService<ProductChangeOutboxPublisherHostedService>();
        var readerDescriptor = services.LastOrDefault(descriptor => descriptor.ServiceType == typeof(IChangeTrackingReader));
        if (readerDescriptor is not null)
        {
            services.Remove(readerDescriptor);
            services.Add(new ServiceDescriptor(typeof(IChangeTrackingReader), provider =>
            {
                var inner = readerDescriptor.ImplementationFactory is not null
                    ? (IChangeTrackingReader)readerDescriptor.ImplementationFactory(provider)
                    : (IChangeTrackingReader)ActivatorUtilities.CreateInstance(provider, readerDescriptor.ImplementationType!);
                return new GapAwareChangeTrackingReader(inner, provider.GetRequiredService<CtPollGapMonitor>());
            }, readerDescriptor.Lifetime));
        }

        return services;
    }

    internal sealed record StockSourceTracking(string Schema, string Table, string PrimaryKey, string ItemIdColumn);

    /// <summary>
    /// The custom stock table to track, or null when the customer's stock is the standard stock summary (already
    /// tracked), no custom source is configured, the value is not a plain <c>schema.table</c> name, or the customer
    /// turned it off (<c>CT:EntityTypes:StockSource=false</c>). The primary key follows the Sepidar convention
    /// <c>&lt;Table&gt;ID</c> unless <c>CT:StockSource:PrimaryKey</c> says otherwise.
    /// </summary>
    internal static StockSourceTracking? ResolveStockSourceTracking(IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration["ServiceProvider:SepidarDb:StockSourceField"])) return null;
        if (bool.TryParse(configuration["CT:EntityTypes:StockSource"], out var enabled) && !enabled) return null;

        var parts = (configuration["ServiceProvider:SepidarDb:StockSourceTable"] ?? string.Empty).Split('.', 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || parts.Any(part => part.Length == 0 || !part.All(character => char.IsLetterOrDigit(character) || character == '_'))) return null;
        if (parts[1].Equals("ItemStockSummary", StringComparison.OrdinalIgnoreCase)) return null;

        var column = configuration["ServiceProvider:SepidarDb:StockSourceItemIdColumn"];
        return new StockSourceTracking(
            parts[0],
            parts[1],
            configuration["CT:StockSource:PrimaryKey"] is { Length: > 0 } key ? key : parts[1] + "ID",
            string.IsNullOrWhiteSpace(column) ? "ItemRef" : column.Trim());
    }
}
