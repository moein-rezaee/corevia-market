using BusinessIdExtension;
using BusinessIdExtension.Abstractions;
using CacheExtension;
using HttpClientRestExtension;
using InvoiceService.Domain.Ports;
using InvoiceService.Domain.Accounting;
using InvoiceService.Infrastructure.CT;
using InvoiceService.Infrastructure.CustomerResolver;
using InvoiceService.Infrastructure.Events;
using InvoiceService.Infrastructure.Sepidar;
using InvoiceService.Infrastructure.SepidarDB;
using InvoiceService.Infrastructure.SepidarRest;
using InvoiceService.Infrastructure.ServiceClients;
using EventBus.Abstractions;
using InvoiceService.Contracts.Events;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension;
using ProviderPolicyExtension.Abstractions;
using ServiceDiscoveryExtension;
using ServiceDiscoveryExtension.Abstractions;
using ServiceAuthExtension;
using WooIntegrationEvents;

namespace InvoiceService.Infrastructure;

public static class DependencyInjection
{
	public static IServiceCollection AddInvoiceInfrastructure(this IServiceCollection services, IConfiguration configuration)
	{
		var providerType = configuration["ServiceProvider:DefaultProvider"] ?? "SepidarRest";
		if (providerType.Equals("SepidarDB", StringComparison.OrdinalIgnoreCase))
		{
			services.AddSepidarDbProvider(configuration);
			// MediatR validates every invoice handler at startup, including the
			// order-to-invoice handler. Register its mapper even when DB is the
			// active provider; the DB provider still rejects unsupported writes at
			// the repository boundary.
			services.AddScoped<IOrderToInvoiceMapper, SepidarRest.Mappers.OrderToInvoiceMapper>();

			// CT (SQL Server Change Tracking) فقط زمانی معنا دارد که مستقیماً به دیتابیس
			// سپیدار وصل باشیم (SepidarDB). برای SepidarRest چنین دیتابیسی اصلاً در دسترس
			// نیست و رجیستر بی‌قید‌وشرط این BackgroundService باعث کرش‌لوپ کل سرویس می‌شود
			// (evidence: docs/roadmaps/services/nikplus-sepidar-integration-incident-roadmap.fa.md).
			services.AddInvoiceCT(configuration);
		}
		else
		{
			services.AddSepidarRestProvider(configuration);
		}
		// The SepidarDB provider registers the real accounting workflow above.
		// Keep the no-op implementation only for non-DB providers; registering it
		// unconditionally here makes the last registration win and silently skips
		// invoice/receipt voucher creation in SepidarDB mode.
		if (!providerType.Equals("SepidarDB", StringComparison.OrdinalIgnoreCase))
		{
			services.AddScoped<IInvoiceAccountingWorkflow, NoopInvoiceAccountingWorkflow>();
		}

		// تنظیمات سرویس‌اختصاصی
		services.Configure<SepidarOptions>(options =>
		{
			options.ProviderName = configuration["SEPIDAR_PROVIDER_NAME"] ?? options.ProviderName;
		});

		services.AddProviderPolicyExtension(configuration);
		services.AddBusinessIdExtension(configuration);
		services.AddHttpClientRestExtension(configuration);
		services.AddCacheExtension(configuration);

		services.Configure<InvoiceAccountingOptions>(configuration.GetSection(InvoiceAccountingOptions.SectionName));
		services.Configure<QuotationReceiptFlowOptions>(configuration.GetSection(QuotationReceiptFlowOptions.SectionName));
		services.Configure<PosPaymentCallbackOptions>(configuration.GetSection(PosPaymentCallbackOptions.SectionName));
		services.AddScoped<IPendingPosPaymentStore, CachePendingPosPaymentStore>();
		services.AddScoped<IApprovedInvoiceReceiptService, ApprovedInvoiceReceiptService>();
		services.AddScoped<IEventHandler<InvoiceApprovedIntegrationEvent>, InvoiceApprovedReceiptHandler>();
		if (providerType.Equals("SepidarDB", StringComparison.OrdinalIgnoreCase))
		{
			services.AddScoped<IEventHandler<PaymentNoticeApprovedIntegrationEvent>, PaymentNoticeApprovedAccountingHandler>();
			services.AddScoped<IEventHandler<WooQuotationCreated>, WooQuotationReceiptHandler>();
		}

		services.AddScoped(sp =>
		{
			var opts = sp.GetRequiredService<IOptions<SepidarOptions>>().Value;
			var policy = sp.GetRequiredService<IProviderPolicy>();
			policy.EnsureProvider(opts.ProviderName);
			var factory = sp.GetRequiredService<IBusinessIdFactory>();
			return factory.Create(opts.ProviderName);
		});

		// ServiceAuth for M2M authentication
		services.AddServiceAuthExtension(configuration);

		// CustomerResolver for mapping phone -> CustomerId (with M2M auth)
		services.Configure<CustomerResolverOptions>(configuration.GetSection(CustomerResolverOptions.SectionName));
		services.AddHttpClient<ICustomerResolver, HttpCustomerResolver>((sp, client) =>
		{
			var options = sp.GetRequiredService<IOptions<CustomerResolverOptions>>().Value;
			var discovery = sp.GetRequiredService<IServiceDiscoveryService>();
			var baseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Customer");
			if (!string.IsNullOrWhiteSpace(baseUrl))
			{
				client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
			}
			client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
		})
		.AddServiceAuth(); // Add M2M Bearer token to requests

		// Service Clients for cross-service communication
		services.Configure<ServiceClientsOptions>(configuration.GetSection(ServiceClientsOptions.SectionName));

		services.AddHttpClient<IOrderServiceClient, OrderServiceClient>((sp, client) =>
		{
			var options = sp.GetRequiredService<IOptions<ServiceClientsOptions>>().Value;
			var discovery = sp.GetRequiredService<IServiceDiscoveryService>();
			var baseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Order");
			client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
			client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
		});

		services.AddHttpClient<ISepidarGatewayClient, SepidarGatewayClient>((sp, client) =>
		{
			var options = sp.GetRequiredService<IOptions<ServiceClientsOptions>>().Value;
			var discovery = sp.GetRequiredService<IServiceDiscoveryService>();
			var baseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Sepidar");
			client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
			client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
		});

		services.AddHttpClient<ICatalogServiceClient, CatalogServiceClient>((sp, client) =>
		{
			var options = sp.GetRequiredService<IOptions<ServiceClientsOptions>>().Value;
			var discovery = sp.GetRequiredService<IServiceDiscoveryService>();
			var baseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Catalog");
			client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
			client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
		})
		.AddServiceAuth(); // Add M2M Bearer token to requests

		services.AddHttpClient<IPosServiceClient, PosServiceClient>((sp, client) =>
		{
			var options = sp.GetRequiredService<IOptions<ServiceClientsOptions>>().Value;
			var discovery = sp.GetRequiredService<IServiceDiscoveryService>();
			var baseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Pos");
			client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
			client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
		});
		// The POS sidecar accepts the callback-start contract only on the local
		// customer host. It is protected by its opaque one-time callback token,
		// not by the Identity M2M endpoint. Adding ServiceAuth here made an
		// unavailable Identity discovery block the invoice -> POS dispatch before
		// the HTTP request was sent.
		services.AddTransient<Lazy<IPosServiceClient>>(sp =>
			new Lazy<IPosServiceClient>(() => sp.GetRequiredService<IPosServiceClient>()));
		services.AddTransient<Lazy<IApprovedInvoiceReceiptService>>(sp =>
			new Lazy<IApprovedInvoiceReceiptService>(() => sp.GetRequiredService<IApprovedInvoiceReceiptService>()));

		return services;
	}
}
