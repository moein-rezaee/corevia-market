using Corevia.Kit.CT.Core;
using Corevia.Kit.CT.Providers.SqlServer;
using InvoiceService.Infrastructure.CT;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InvoiceService.Infrastructure.CT;

public static class InvoiceCTExtensions
{
    public static IServiceCollection AddInvoiceCT(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCTExtension(configuration, registry =>
        {
            registry.Register(new ChangeTrackingEntityMapping
            {
                EntityType = "Invoice",
                Schema = "SLS",
                Table = "Invoice",
                PrimaryKey = "InvoiceId"
            });
            registry.Register(new ChangeTrackingEntityMapping
            {
                EntityType = "ApprovedReceipt",
                Schema = "RPA",
                Table = "ReceiptHeader",
                PrimaryKey = "ReceiptHeaderId"
            });
        });
        services.AddSqlServerCTProvider();
        services.AddCTHandler<InvoiceApprovalCTHandler>();
        services.AddCTHandler<PaymentNoticeApprovalCTHandler>();
        services.Configure<InvoiceApprovalOptions>(configuration.GetSection(InvoiceApprovalOptions.SectionName));
        return services;
    }
}
