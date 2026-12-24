using InvoiceService.Infrastructure.SepidarDB.Models;
using Microsoft.EntityFrameworkCore;

namespace InvoiceService.Infrastructure.SepidarDB.Data;

/// <summary>
/// DbContext for Sepidar database with full CRUD support
/// Maps internal entities to Sepidar database tables using Fluent API
/// </summary>
internal sealed class SepidarDbContext : DbContext
{
	public SepidarDbContext(DbContextOptions<SepidarDbContext> options) : base(options)
	{
		// Change tracking is enabled for write operations
	}

	public DbSet<InvoiceEntity> Invoices => Set<InvoiceEntity>();
	public DbSet<InvoiceItemEntity> InvoiceItems => Set<InvoiceItemEntity>();
	public DbSet<QuotationSnapshot> Quotations => Set<QuotationSnapshot>();
	public DbSet<QuotationItemSnapshot> QuotationItems => Set<QuotationItemSnapshot>();
	public DbSet<ReceiptEntity> Receipts => Set<ReceiptEntity>();
	public DbSet<ReceiptDraftEntity> ReceiptDrafts => Set<ReceiptDraftEntity>();
	public DbSet<ReceiptPosEntity> ReceiptPosPayments => Set<ReceiptPosEntity>();
	public DbSet<PartyAccountingEntity> CustomerParties => Set<PartyAccountingEntity>();
	public DbSet<PaymentNoticeAccountingApplicationEntity> PaymentNoticeAccountingApplications
		=> Set<PaymentNoticeAccountingApplicationEntity>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);

		ConfigureInvoice(modelBuilder);
		ConfigureInvoiceItem(modelBuilder);
		ConfigureQuotationSnapshots(modelBuilder);
		ConfigureReceipt(modelBuilder);
		ConfigureReceiptDraft(modelBuilder);
		ConfigureReceiptPos(modelBuilder);
		ConfigurePartyAccounting(modelBuilder);
		ConfigurePaymentNoticeAccountingApplication(modelBuilder);
	}

	private static void ConfigureInvoice(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<InvoiceEntity>(entity =>
		{
			entity.ToTable("Invoice", "SLS");
			entity.HasKey(e => e.InvoiceId);

			entity.Property(e => e.InvoiceId).HasColumnName("InvoiceId");
			entity.Property(e => e.Guid).HasColumnName("Guid").HasMaxLength(36);
			entity.Property(e => e.Number).HasColumnName("Number");
			entity.Property(e => e.Description).HasColumnName("Description").HasMaxLength(500);
			entity.Property(e => e.Date).HasColumnName("Date");
			entity.Property(e => e.QuotationRef).HasColumnName("QuotationRef");
			entity.Property(e => e.OrderRef).HasColumnName("OrderRef");
			entity.Property(e => e.CustomerRef).HasColumnName("CustomerPartyRef");
			entity.Property(e => e.CustomerRealName).HasColumnName("CustomerRealName");
			entity.Property(e => e.CustomerRealNameEn).HasColumnName("CustomerRealName_En");
			entity.Property(e => e.CurrencyRef).HasColumnName("CurrencyRef");
			entity.Property(e => e.SLRef).HasColumnName("SLRef");
			entity.Property(e => e.DeliveryLocationRef).HasColumnName("DeliveryLocationRef");
			entity.Property(e => e.Rate).HasColumnName("Rate").HasConversion<decimal>();
			entity.Property(e => e.SaleTypeRef).HasColumnName("SaleTypeRef");
			entity.Property(e => e.AddressRef).HasColumnName("PartyAddressRef");
			entity.Property(e => e.Price).HasColumnName("Price").HasConversion<decimal>();
			entity.Property(e => e.Tax).HasColumnName("Tax").HasConversion<decimal>();
			entity.Property(e => e.Duty).HasColumnName("Duty").HasConversion<decimal>();
			entity.Property(e => e.Discount).HasColumnName("Discount").HasConversion<decimal>();
			entity.Property(e => e.Addition).HasColumnName("Addition").HasConversion<decimal>();
			entity.Property(e => e.NetPrice).HasColumnName("NetPrice").HasConversion<decimal>().ValueGeneratedOnAddOrUpdate();
			entity.Property(e => e.StateRef).HasColumnName("State");
			entity.Property(e => e.PriceInBaseCurrency).HasColumnName("PriceInBaseCurrency").HasConversion<decimal>();
			entity.Property(e => e.DiscountInBaseCurrency).HasColumnName("DiscountInBaseCurrency").HasConversion<decimal>();
			entity.Property(e => e.AdditionInBaseCurrency).HasColumnName("AdditionInBaseCurrency").HasConversion<decimal>();
			entity.Property(e => e.TaxInBaseCurrency).HasColumnName("TaxInBaseCurrency").HasConversion<decimal>();
			entity.Property(e => e.DutyInBaseCurrency).HasColumnName("DutyInBaseCurrency").HasConversion<decimal>();
			entity.Property(e => e.AdditionFactorVatEffective).HasColumnName("AdditionFactor_VatEffective").HasConversion<decimal>();
			entity.Property(e => e.AdditionFactorInBaseCurrencyVatEffective).HasColumnName("AdditionFactorInBaseCurrency_VatEffective").HasConversion<decimal>();
			entity.Property(e => e.AdditionFactorVatIneffective).HasColumnName("AdditionFactor_VatIneffective").HasConversion<decimal>();
			entity.Property(e => e.AdditionFactorInBaseCurrencyVatIneffective).HasColumnName("AdditionFactorInBaseCurrency_VatIneffective").HasConversion<decimal>();
			entity.Property(e => e.NetPriceInBaseCurrency).HasColumnName("NetPriceInBaseCurrency").HasConversion<decimal>();
			entity.Property(e => e.Version).HasColumnName("Version");
			entity.Property(e => e.Creator).HasColumnName("Creator");
			entity.Property(e => e.CreationDate).HasColumnName("CreationDate");
			entity.Property(e => e.LastModifier).HasColumnName("LastModifier");
			entity.Property(e => e.LastModificationDate).HasColumnName("LastModificationDate");
			entity.Property(e => e.FiscalYearRef).HasColumnName("FiscalYearRef");
			entity.Property(e => e.VoucherRef).HasColumnName("VoucherRef");
			entity.Property(e => e.AgreementRef).HasColumnName("AgreementRef");
			entity.Property(e => e.ShouldControlCustomerCredit).HasColumnName("ShouldControlCustomerCredit");
			entity.Property(e => e.SettlementType).HasColumnName("SettlementType");
			entity.Property(e => e.TaxPayerBillIssueDateTime).HasColumnName("TaxPayerBillIssueDateTime");
			entity.Property(e => e.BaseOnInventoryDelivery).HasColumnName("BaseOnInventoryDelivery");

			entity.HasMany(e => e.Items)
		  .WithOne(i => i.Invoice)
		  .HasForeignKey(i => i.InvoiceRef)
		  .OnDelete(DeleteBehavior.NoAction);
		});
	}

	private static void ConfigureReceiptPos(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<ReceiptPosEntity>(entity =>
		{
			entity.ToTable("ReceiptPos", "RPA");
			entity.HasKey(e => e.ReceiptPosId);

			entity.Property(e => e.ReceiptPosId).HasColumnName("ReceiptPosId");
			entity.Property(e => e.PosRef).HasColumnName("PosRef");
			entity.Property(e => e.Amount).HasColumnName("Amount");
			entity.Property(e => e.State).HasColumnName("State");
			entity.Property(e => e.Version).HasColumnName("Version");
			entity.Property(e => e.ReceiptHeaderRef).HasColumnName("ReceiptHeaderRef");
			entity.Property(e => e.HeaderNumber).HasColumnName("HeaderNumber");
			entity.Property(e => e.HeaderDate).HasColumnName("HeaderDate");
			entity.Property(e => e.CurrencyRef).HasColumnName("CurrencyRef");
			entity.Property(e => e.Rate).HasColumnName("Rate");
			entity.Property(e => e.AmountInBaseCurrency).HasColumnName("AmountInBaseCurrency");
			entity.Property(e => e.TrackingCode).HasColumnName("TrackingCode");

			entity.HasOne(e => e.Receipt)
				.WithMany(e => e.PosPayments)
				.HasForeignKey(e => e.ReceiptHeaderRef)
				.OnDelete(DeleteBehavior.NoAction);
		});
	}

	private static void ConfigureInvoiceItem(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<InvoiceItemEntity>(entity =>
		{
			entity.ToTable("InvoiceItem", "SLS");
			entity.HasKey(e => e.InvoiceItemId);

			entity.Property(e => e.InvoiceItemId).HasColumnName("InvoiceItemId");
			// Sepidar02 does not expose Guid on SLS.InvoiceItem.
			entity.Ignore(e => e.Guid);
			entity.Property(e => e.InvoiceRef).HasColumnName("InvoiceRef");
			entity.Property(e => e.RowId).HasColumnName("RowId");
			entity.Property(e => e.ItemRef).HasColumnName("ItemRef");
			// Item title is resolved from the catalog in this Sepidar schema.
			entity.Ignore(e => e.ItemTitle);
			entity.Property(e => e.TracingRef).HasColumnName("TracingRef");
			entity.Property(e => e.StockRef).HasColumnName("StockRef");
			entity.Property(e => e.Quantity).HasColumnName("Quantity").HasConversion<decimal>();
			entity.Property(e => e.SecondaryQuantity).HasColumnName("SecondaryQuantity").HasConversion<decimal>();
			entity.Property(e => e.Fee).HasColumnName("Fee").HasConversion<decimal>();
			entity.Property(e => e.Price).HasColumnName("Price").HasConversion<decimal>();
			entity.Property(e => e.PriceInBaseCurrency).HasColumnName("PriceInBaseCurrency").HasConversion<decimal>();
			entity.Property(e => e.Discount).HasColumnName("Discount").HasConversion<decimal>();
			entity.Property(e => e.DiscountInBaseCurrency).HasColumnName("DiscountInBaseCurrency").HasConversion<decimal>();
			entity.Property(e => e.PriceInfoDiscountRate).HasColumnName("PriceInfoDiscountRate").HasConversion<decimal>();
			entity.Property(e => e.PriceInfoPriceDiscount).HasColumnName("PriceInfoPriceDiscount").HasConversion<decimal>();
			entity.Property(e => e.PriceInfoPercentDiscount).HasColumnName("PriceInfoPercentDiscount").HasConversion<decimal>();
			entity.Property(e => e.CustomerDiscount).HasColumnName("CustomerDiscount").HasConversion<decimal>();
			entity.Property(e => e.CustomerDiscountRate).HasColumnName("CustomerDiscountRate").HasConversion<decimal>();
			entity.Property(e => e.AggregateAmountDiscountRate).HasColumnName("AggregateAmountDiscountRate").HasConversion<decimal>();
			entity.Property(e => e.AggregateAmountPriceDiscount).HasColumnName("AggregateAmountPriceDiscount").HasConversion<decimal>();
			entity.Property(e => e.AggregateAmountPercentDiscount).HasColumnName("AggregateAmountPercentDiscount").HasConversion<decimal>();
			entity.Property(e => e.Tax).HasColumnName("Tax").HasConversion<decimal>();
			entity.Property(e => e.AdditionInBaseCurrency).HasColumnName("AdditionInBaseCurrency").HasConversion<decimal>();
			entity.Property(e => e.TaxInBaseCurrency).HasColumnName("TaxInBaseCurrency").HasConversion<decimal>();
			entity.Property(e => e.Duty).HasColumnName("Duty").HasConversion<decimal>();
			entity.Property(e => e.DutyInBaseCurrency).HasColumnName("DutyInBaseCurrency").HasConversion<decimal>();
			entity.Property(e => e.Addition).HasColumnName("Addition").HasConversion<decimal>();
			entity.Property(e => e.NetPrice).HasColumnName("NetPrice").HasConversion<decimal>().ValueGeneratedOnAddOrUpdate();
			entity.Property(e => e.AdditionFactorVatEffective).HasColumnName("AdditionFactor_VatEffective").HasConversion<decimal>();
			entity.Property(e => e.AdditionFactorInBaseCurrencyVatEffective).HasColumnName("AdditionFactorInBaseCurrency_VatEffective").HasConversion<decimal>();
			entity.Property(e => e.AdditionFactorVatIneffective).HasColumnName("AdditionFactor_VatIneffective").HasConversion<decimal>();
			entity.Property(e => e.AdditionFactorInBaseCurrencyVatIneffective).HasColumnName("AdditionFactorInBaseCurrency_VatIneffective").HasConversion<decimal>();
			entity.Property(e => e.NetPriceInBaseCurrency).HasColumnName("NetPriceInBaseCurrency").HasConversion<decimal>();
			entity.Property(e => e.Rate).HasColumnName("Rate").HasConversion<decimal>();
			entity.Property(e => e.QuotationItemRef).HasColumnName("QuotationItemRef");
			entity.Property(e => e.OrderItemRef).HasColumnName("OrderItemRef");
			entity.Property(e => e.Description).HasColumnName("Description").HasMaxLength(500);
			entity.Property(e => e.DescriptionEn).HasColumnName("Description_En").HasMaxLength(500);
			entity.Property(e => e.IsAggregateDiscountInvoiceItem).HasColumnName("IsAggregateDiscountInvoiceItem");
			entity.Property(e => e.ProductPackQuantity).HasColumnName("ProductPackQuantity").HasConversion<decimal>();
			entity.Property(e => e.DiscountInvoiceItemRef).HasColumnName("DiscountInvoiceItemRef");
			entity.Property(e => e.ProductPackRef).HasColumnName("ProductPackRef");
			entity.Property(e => e.DiscountItemGroupRef).HasColumnName("DiscountItemGroupRef");
			entity.Property(e => e.BankFeeForCurrencySale).HasColumnName("BankFeeForCurrencySale").HasConversion<decimal>();
			entity.Property(e => e.BankFeeForCurrencySaleInBaseCurrency).HasColumnName("BankFeeForCurrencySaleInBaseCurrency").HasConversion<decimal>();
			entity.Property(e => e.TaxPayerCurrencyPurchaseRate).HasColumnName("TaxPayerCurrencyPurchaseRate").HasConversion<decimal>();
		});
	}

	private static void ConfigureQuotationSnapshots(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<QuotationSnapshot>(entity =>
		{
			entity.HasNoKey().ToTable("Quotation", "SLS");
			// The snapshot property names differ from the real SLS.Quotation column names;
			// a direct DbSet query (receipt creation) failed with "Invalid column name".
			entity.Property(e => e.CustomerRealNameEn).HasColumnName("CustomerRealName_En");
			entity.Property(e => e.AdditionFactorVatEffective).HasColumnName("AdditionFactor_VatEffective");
			entity.Property(e => e.AdditionFactorInBaseCurrencyVatEffective).HasColumnName("AdditionFactorInBaseCurrency_VatEffective");
			entity.Property(e => e.AdditionFactorVatIneffective).HasColumnName("AdditionFactor_VatIneffective");
			entity.Property(e => e.AdditionFactorInBaseCurrencyVatIneffective).HasColumnName("AdditionFactorInBaseCurrency_VatIneffective");
		});
		modelBuilder.Entity<QuotationItemSnapshot>(entity =>
		{
			entity.HasNoKey().ToTable("QuotationItem", "SLS");
		});
	}

	private static void ConfigureReceipt(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<ReceiptEntity>(entity =>
		{
			entity.ToTable("ReceiptHeader", "RPA");
			entity.HasKey(e => e.ReceiptHeaderId);

			entity.Property(e => e.ReceiptHeaderId).HasColumnName("ReceiptHeaderId");
			entity.Property(e => e.Type).HasColumnName("Type");
			entity.Property(e => e.AccountSlRef).HasColumnName("AccountSlRef");
			entity.Property(e => e.DlRef).HasColumnName("DlRef");
			entity.Property(e => e.Number).HasColumnName("Number");
			entity.Property(e => e.CurrencyRef).HasColumnName("CurrencyRef");
			entity.Property(e => e.Guid).HasColumnName("Guid").HasMaxLength(36);
			entity.Property(e => e.Date).HasColumnName("Date");
			entity.Property(e => e.Description).HasColumnName("Description").HasMaxLength(500);
			entity.Property(e => e.Discount).HasColumnName("Discount");
			entity.Property(e => e.TotalAmount).HasColumnName("TotalAmount");
			entity.Property(e => e.ItemType).HasColumnName("ItemType");
			entity.Property(e => e.State).HasColumnName("State");
			entity.Property(e => e.CreatorForm).HasColumnName("CreatorForm").HasMaxLength(100);
			entity.Property(e => e.Creator).HasColumnName("Creator");
			entity.Property(e => e.CreationDate).HasColumnName("CreationDate");
			entity.Property(e => e.LastModifier).HasColumnName("LastModifier");
			entity.Property(e => e.LastModificationDate).HasColumnName("LastModificationDate");
			entity.Property(e => e.Version).HasColumnName("Version");
			entity.Property(e => e.Rate).HasColumnName("Rate");
			entity.Property(e => e.Amount).HasColumnName("Amount");
			entity.Property(e => e.AmountInBaseCurrency).HasColumnName("AmountInBaseCurrency");
			entity.Property(e => e.FiscalYearRef).HasColumnName("FiscalYearRef");
			entity.Property(e => e.VoucherRef).HasColumnName("VoucherRef");
			entity.Property(e => e.TotalAmountInBaseCurrency).HasColumnName("TotalAmountInBaseCurrency");
			// Sepidar calculates this value; it must be read-only for direct receipt inserts.
			entity.Property(e => e.ReceiptAmount)
				.HasColumnName("ReceiptAmount")
				.ValueGeneratedOnAddOrUpdate();

			entity.HasMany(e => e.Drafts)
		  .WithOne(d => d.Receipt)
		  .HasForeignKey(d => d.ReceiptHeaderRef)
		  .OnDelete(DeleteBehavior.NoAction);
		});
	}

	private static void ConfigureReceiptDraft(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<ReceiptDraftEntity>(entity =>
		{
			entity.ToTable("ReceiptDraft", "RPA");
			entity.HasKey(e => e.ReceiptDraftId);

			entity.Property(e => e.ReceiptDraftId).HasColumnName("ReceiptDraftId");
			entity.Property(e => e.ReceiptHeaderRef).HasColumnName("ReceiptHeaderRef");
			entity.Property(e => e.Date).HasColumnName("Date");
			entity.Property(e => e.Description).HasColumnName("Description").HasMaxLength(500);
			entity.Property(e => e.Number).HasColumnName("Number").HasMaxLength(50);
			entity.Property(e => e.BankAccountRef).HasColumnName("BankAccountRef");
			entity.Property(e => e.Amount).HasColumnName("Amount");
			entity.Property(e => e.Version).HasColumnName("Version");
			entity.Property(e => e.HeaderNumber).HasColumnName("HeaderNumber");
			entity.Property(e => e.HeaderDate).HasColumnName("HeaderDate");
			entity.Property(e => e.CurrencyRef).HasColumnName("CurrencyRef");
			entity.Property(e => e.Rate).HasColumnName("Rate");
			entity.Property(e => e.AmountInBaseCurrency).HasColumnName("AmountInBaseCurrency");
		});
	}

	private static void ConfigurePartyAccounting(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<PartyAccountingEntity>(entity =>
		{
			entity.ToTable("Party", "GNR");
			entity.HasKey(e => e.PartyId);

			entity.Property(e => e.PartyId).HasColumnName("PartyId");
			entity.Property(e => e.DLRef).HasColumnName("DLRef");
			entity.Property(e => e.CustomerRemaining).HasColumnName("CustomerRemaining").HasPrecision(19, 4);
			entity.Property(e => e.Version).HasColumnName("Version");
			entity.Property(e => e.LastModifier).HasColumnName("LastModifier");
			entity.Property(e => e.LastModificationDate).HasColumnName("LastModificationDate");
		});
	}

	private static void ConfigurePaymentNoticeAccountingApplication(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<PaymentNoticeAccountingApplicationEntity>(entity =>
		{
			entity.ToTable("InvoicePaymentNoticeAccountingApplied", "Corevia");
			entity.HasKey(e => e.ReceiptHeaderRef);

			entity.Property(e => e.ReceiptHeaderRef).HasColumnName("ReceiptHeaderRef");
			entity.Property(e => e.InvoiceRef).HasColumnName("InvoiceRef");
			entity.Property(e => e.CustomerPartyRef).HasColumnName("CustomerPartyRef");
			entity.Property(e => e.CustomerDlRef).HasColumnName("CustomerDlRef");
			entity.Property(e => e.Amount).HasColumnName("Amount").HasPrecision(19, 4);
			entity.Property(e => e.EventId).HasColumnName("EventId").HasMaxLength(100);
			entity.Property(e => e.AppliedAt).HasColumnName("AppliedAt");
		});
	}
}
