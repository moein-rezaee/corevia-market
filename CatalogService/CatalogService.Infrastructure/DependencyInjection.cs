using System;
using BusinessIdExtension;
using BusinessIdExtension.Abstractions;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Products;
using CatalogService.Infrastructure.Sepidar;
using CatalogService.Infrastructure.SepidarDB;
using CatalogService.Infrastructure.SepidarRest;
using CatalogService.Infrastructure.CT;
using CatalogService.Infrastructure.Media;
using CatalogService.Infrastructure.SyncJobs;
using DataSyncExtension;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension;
using ProviderPolicyExtension.Abstractions;

namespace CatalogService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCatalogInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var providerType = configuration["ServiceProvider:DefaultProvider"] ?? "SepidarRest";
        var useDbProvider = providerType.Equals("SepidarDB", StringComparison.OrdinalIgnoreCase);

        if (useDbProvider)
        {
            services.AddSepidarDbProvider(configuration);
            // برای SepidarDB از DirectProductRepository استفاده می‌کنیم (بدون cache)
            services.AddScoped<IProductRepository, DirectProductRepository>();

            // CT (SQL Server Change Tracking) فقط زمانی معنا دارد که مستقیماً به دیتابیس
            // سپیدار وصل باشیم (SepidarDB). برای SepidarRest چنین دیتابیسی اصلاً در دسترس
            // نیست و رجیستر بی‌قید‌وشرط این BackgroundService باعث کرش‌لوپ کل سرویس می‌شود
            // (evidence: docs/roadmaps/services/nikplus-sepidar-integration-incident-roadmap.fa.md).
            services.AddCatalogCT(configuration);
        }
        else
        {
            services.AddSepidarRestProvider(configuration);
            // برای SepidarRest از CachedProductRepository استفاده می‌کنیم (با cache)
            services.AddScoped<IProductRepository, CachedProductRepository>();
        }

        var minioOptions = new MinioOptions
        {
            Enabled = !bool.TryParse(configuration["ProductMedia:Enabled"], out var mediaEnabled) || mediaEnabled,
            InternalBaseUrl = configuration["MINIO_INTERNAL_BASE_URL"] ?? "http://minio:9000",
            Bucket = configuration["MINIO_BUCKET"] ?? "nik-plus",
            ProductPrefixRoot = configuration["MINIO_PRODUCT_PREFIX_ROOT"] ?? "product/",
            PublicBaseUrl = configuration["PRODUCT_MEDIA_PUBLIC_BASE_URL"] ?? "https://nikplusco.ir/minio/nikplus/",
            CacheTtl = TimeSpan.FromHours(24)
        };
        services.AddSingleton(minioOptions);

        services.AddHttpClient("MinioList", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        services.AddScoped(sp =>
            new MinioObjectListClient(
                sp.GetRequiredService<IHttpClientFactory>().CreateClient("MinioList"),
                sp.GetRequiredService<MinioOptions>()));

        services.AddScoped<IProductMediaResolver, ProductMediaResolver>();
        services.AddScoped<IProductMediaWarmupService, ProductMediaWarmupService>();

        // تنظیمات سرویس‌اختصاصی
        services.Configure<SepidarOptions>(options =>
        {
            configuration.GetSection("Sepidar").Bind(options);
            options.ProviderName = configuration["SEPIDAR_PROVIDER_NAME"] ?? options.ProviderName;
            options.CacheTtl ??= new SepidarCacheTtlOptions();
            options.PriceFilters ??= new SepidarPriceFilterOptions();
        });

        services.AddProviderPolicyExtension(configuration);
        services.AddBusinessIdExtension(configuration);
        services.AddScoped<IBusinessIdEncoder>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<SepidarOptions>>().Value;
            var policy = sp.GetRequiredService<IProviderPolicy>();
            policy.EnsureProvider(opts.ProviderName);
            var factory = sp.GetRequiredService<IBusinessIdFactory>();
            return factory.Create(opts.ProviderName);
        });

        // Sync services - برای SepidarDB از NoOp استفاده می‌کنیم چون نیازی به sync نیست
        if (useDbProvider)
        {
            services.AddScoped<IUnitSyncService, NoOpUnitSyncService>();
            services.AddScoped<ICurrencySyncService, NoOpCurrencySyncService>();
            services.AddScoped<IStockSyncService, NoOpStockSyncService>();
            services.AddScoped<ISaleTypeSyncService, NoOpSaleTypeSyncService>();
            services.AddScoped<IItemSyncService, NoOpItemSyncService>();
            services.AddScoped<IPriceSyncService, NoOpPriceSyncService>();
            services.AddScoped<IProductSyncService, NoOpProductSyncService>();
        }
        else
        {
            services.AddScoped<IUnitSyncService, UnitSyncService>();
            services.AddScoped<ICurrencySyncService, CurrencySyncService>();
            services.AddScoped<IStockSyncService, StockSyncService>();
            services.AddScoped<ISaleTypeSyncService, SaleTypeSyncService>();
            services.AddScoped<IItemSyncService, ItemSyncService>();
            services.AddScoped<IPriceSyncService, PriceSyncService>();
            services.AddScoped<IProductSyncService, ProductSyncService>();

            // DataSync jobs - only for SepidarRest provider (cache warmup)
            services.AddDataSyncJob<UnitCacheWarmupJob>();
            services.AddDataSyncJob<CurrencyCacheWarmupJob>();
            services.AddDataSyncJob<StockCacheWarmupJob>();
            services.AddDataSyncJob<SaleTypeCacheWarmupJob>();
            services.AddDataSyncJob<ItemCacheWarmupJob>();
            services.AddDataSyncJob<PriceWarmupJob>();
            services.AddDataSyncJob<ProductWarmupJob>();
            services.AddDataSyncJob<ProductImagesWarmupJob>();
        }

        return services;
    }
}
