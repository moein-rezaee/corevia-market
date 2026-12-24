using OrderService.Infrastructure.SepidarDB.Models;
using Microsoft.EntityFrameworkCore;

namespace OrderService.Infrastructure.SepidarDB.Data;

/// <summary>
/// DbContext for Sepidar database with full CRUD support
/// Maps internal entities to Sepidar database tables using Fluent API
/// </summary>
internal sealed class SepidarDbContext(DbContextOptions<SepidarDbContext> options) : DbContext(options)
{
	public DbSet<QuotationEntity> Quotations => Set<QuotationEntity>();
	public DbSet<QuotationItemEntity> QuotationItems => Set<QuotationItemEntity>();
	public DbSet<QuotationCommissionBrokerEntity> QuotationCommissionBrokers => Set<QuotationCommissionBrokerEntity>();
	public DbSet<FiscalYearEntity> FiscalYears => Set<FiscalYearEntity>();
	public DbSet<ExtraDataEntity> ExtraData => Set<ExtraDataEntity>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);

		ConfigureQuotation(modelBuilder);
		ConfigureQuotationItem(modelBuilder);
		ConfigureQuotationCommissionBroker(modelBuilder);
		ConfigureFiscalYear(modelBuilder);
		ConfigureExtraData(modelBuilder);
	}

	private static void ConfigureExtraData(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<ExtraDataEntity>(entity =>
		{
			entity.ToTable("ExtraData", "FMK");
			entity.HasKey(row => row.ExtraDataId);
			entity.Property(row => row.ExtraDataId).HasColumnName("ExtraDataID").ValueGeneratedNever();
			entity.Property(row => row.EntityTypeName).HasColumnName("EntityTypeName").HasColumnType("varchar(1000)");
			entity.Property(row => row.EntityRef).HasColumnName("EntityRef");
			entity.Property(row => row.Note).HasColumnName("Note");
			entity.Property(row => row.Version).HasColumnName("Version");
		});
	}

	private static void ConfigureQuotationCommissionBroker(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<QuotationCommissionBrokerEntity>(entity =>
		{
			entity.ToTable("QuotationCommissionBroker", "SLS");
			entity.HasKey(row => row.QuotationCommissionBrokerId);
			entity.Property(row => row.QuotationCommissionBrokerId).HasColumnName("QuotationCommissionBrokerID");
			entity.Property(row => row.QuotationRef).HasColumnName("QuotationRef");
			entity.Property(row => row.PartyRef).HasColumnName("PartyRef");
			entity.Property(row => row.SalePortionPercent).HasColumnName("SalePortionPercent").HasColumnType("decimal(5,2)");
		});
	}

	private static void ConfigureFiscalYear(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<FiscalYearEntity>(entity =>
		{
			entity.ToTable("FiscalYear", "FMK");
			entity.HasKey(e => e.FiscalYearId);
			entity.Property(e => e.FiscalYearId).HasColumnName("FiscalYearId");
			entity.Property(e => e.Title).HasColumnName("Title").HasMaxLength(100);
			entity.Property(e => e.StartDate).HasColumnName("StartDate");
			entity.Property(e => e.EndDate).HasColumnName("EndDate");
			entity.Property(e => e.Status).HasColumnName("Status");
		});
	}

	private static void ConfigureQuotation(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<QuotationEntity>(entity =>
		{
			entity.ToTable("Quotation", "SLS");
			entity.HasKey(e => e.QuotationId);

			entity.Property(e => e.QuotationId).HasColumnName("QuotationId");
			entity.Property(e => e.Guid).HasColumnName("Guid").HasMaxLength(36);
			entity.Property(e => e.Number).HasColumnName("Number");
			entity.Property(e => e.Date).HasColumnName("Date");
			entity.Property(e => e.ExpirationDate).HasColumnName("ExpirationDate");
			entity.Property(e => e.Closed).HasColumnName("Closed");
			entity.Property(e => e.CurrencyRef).HasColumnName("CurrencyRef");
			entity.Property(e => e.CustomerPartyRef).HasColumnName("CustomerPartyRef");
			entity.Property(e => e.CustomerRealName).HasColumnName("CustomerRealName").HasMaxLength(255);
			entity.Property(e => e.PartyAddressRef).HasColumnName("PartyAddressRef");
			entity.Property(e => e.SaleTypeRef).HasColumnName("SaleTypeRef");
			entity.Property(e => e.DeliveryLocationRef).HasColumnName("DeliveryLocationRef");
			entity.Property(e => e.Price).HasColumnName("Price").HasColumnType("decimal(19,4)");
			entity.Property(e => e.PriceInBaseCurrency).HasColumnName("PriceInBaseCurrency").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Discount).HasColumnName("Discount").HasColumnType("decimal(19,4)");
			entity.Property(e => e.DiscountInBaseCurrency).HasColumnName("DiscountInBaseCurrency").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Tax).HasColumnName("Tax").HasColumnType("decimal(19,4)");
			entity.Property(e => e.TaxInBaseCurrency).HasColumnName("TaxInBaseCurrency").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Duty).HasColumnName("Duty").HasColumnType("decimal(19,4)");
			entity.Property(e => e.DutyInBaseCurrency).HasColumnName("DutyInBaseCurrency").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Addition).HasColumnName("Addition").HasColumnType("decimal(19,4)");
			entity.Property(e => e.AdditionInBaseCurrency).HasColumnName("AdditionInBaseCurrency").HasColumnType("decimal(19,4)");
			entity.Property(e => e.AdditionFactor_VatEffective).HasColumnName("AdditionFactor_VatEffective").HasColumnType("decimal(19,4)");
			entity.Property(e => e.AdditionFactorInBaseCurrency_VatEffective).HasColumnName("AdditionFactorInBaseCurrency_VatEffective").HasColumnType("decimal(19,4)");
			entity.Property(e => e.AdditionFactor_VatIneffective).HasColumnName("AdditionFactor_VatIneffective").HasColumnType("decimal(19,4)");
			entity.Property(e => e.AdditionFactorInBaseCurrency_VatIneffective).HasColumnName("AdditionFactorInBaseCurrency_VatIneffective").HasColumnType("decimal(19,4)");
			entity.Property(e => e.NetPriceInBaseCurrency).HasColumnName("NetPriceInBaseCurrency").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Rate).HasColumnName("Rate").HasColumnType("decimal(26,16)");
			entity.Property(e => e.Version).HasColumnName("Version");
			entity.Property(e => e.Creator).HasColumnName("Creator");
			entity.Property(e => e.CreationDate).HasColumnName("CreationDate");
			entity.Property(e => e.LastModifier).HasColumnName("LastModifier");
			entity.Property(e => e.LastModificationDate).HasColumnName("LastModificationDate");
			entity.Property(e => e.FiscalYearRef).HasColumnName("FiscalYearRef");
			entity.Property(e => e.ReceiptRef).HasColumnName("ReceiptRef");
			entity.Property(e => e.PaymentRef).HasColumnName("PaymentRef");
			// SLS.Quotation has no Description column (verified on the ItPaj Sepidar
			// database). The header description lives on the first quotation line;
			// see QuotationHeaderDescription. Kept as an in-memory property only.
			entity.Ignore(e => e.Description);

			// NetPrice is computed column - ignore it
			entity.Ignore(e => e.Items);

			entity.HasMany(e => e.Items)
			  .WithOne(i => i.Quotation)
			  .HasForeignKey(i => i.QuotationRef)
			  .OnDelete(DeleteBehavior.NoAction);
		});
	}

	private static void ConfigureQuotationItem(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<QuotationItemEntity>(entity =>
		{
			entity.ToTable("QuotationItem", "SLS");
			entity.HasKey(e => e.QuotationItemId);

			entity.Property(e => e.QuotationItemId).HasColumnName("QuotationItemID");
			entity.Property(e => e.QuotationRef).HasColumnName("QuotationRef");
			entity.Property(e => e.RowId).HasColumnName("RowID");
			entity.Property(e => e.ItemRef).HasColumnName("ItemRef");
			entity.Property(e => e.TracingRef).HasColumnName("TracingRef");
			entity.Property(e => e.StockRef).HasColumnName("StockRef");
			entity.Property(e => e.Quantity).HasColumnName("Quantity").HasColumnType("decimal(19,4)");
			entity.Property(e => e.SecondaryQuantity).HasColumnName("SecondaryQuantity").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Fee).HasColumnName("Fee").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Price).HasColumnName("Price").HasColumnType("decimal(19,4)");
			entity.Property(e => e.PriceInBaseCurrency).HasColumnName("PriceInBaseCurrency").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Discount).HasColumnName("Discount").HasColumnType("decimal(19,4)");
			entity.Property(e => e.DiscountInBaseCurrency).HasColumnName("DiscountInBaseCurrency").HasColumnType("decimal(19,4)");
			entity.Property(e => e.PriceInfoDiscountRate).HasColumnName("PriceInfoDiscountRate").HasColumnType("decimal(5,2)");
			entity.Property(e => e.PriceInfoPriceDiscount).HasColumnName("PriceInfoPriceDiscount").HasColumnType("decimal(19,4)");
			entity.Property(e => e.PriceInfoPercentDiscount).HasColumnName("PriceInfoPercentDiscount").HasColumnType("decimal(19,4)");
			entity.Property(e => e.AggregateAmountDiscountRate).HasColumnName("AggregateAmountDiscountRate").HasColumnType("decimal(5,2)");
			entity.Property(e => e.AggregateAmountPriceDiscount).HasColumnName("AggregateAmountPriceDiscount").HasColumnType("decimal(19,4)");
			entity.Property(e => e.AggregateAmountPercentDiscount).HasColumnName("AggregateAmountPercentDiscount").HasColumnType("decimal(19,4)");
			entity.Property(e => e.CustomerDiscount).HasColumnName("CustomerDiscount").HasColumnType("decimal(19,4)");
			entity.Property(e => e.CustomerDiscountRate).HasColumnName("CustomerDiscountRate").HasColumnType("decimal(5,2)");
			entity.Property(e => e.Addition).HasColumnName("Addition").HasColumnType("decimal(19,4)");
			entity.Property(e => e.AdditionInBaseCurrency).HasColumnName("AdditionInBaseCurrency").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Tax).HasColumnName("Tax").HasColumnType("decimal(19,4)");
			entity.Property(e => e.TaxInBaseCurrency).HasColumnName("TaxInBaseCurrency").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Duty).HasColumnName("Duty").HasColumnType("decimal(19,4)");
			entity.Property(e => e.DutyInBaseCurrency).HasColumnName("DutyInBaseCurrency").HasColumnType("decimal(19,4)");
			entity.Property(e => e.AdditionFactor_VatEffective).HasColumnName("AdditionFactor_VatEffective").HasColumnType("decimal(19,4)");
			entity.Property(e => e.AdditionFactorInBaseCurrency_VatEffective).HasColumnName("AdditionFactorInBaseCurrency_VatEffective").HasColumnType("decimal(19,4)");
			entity.Property(e => e.AdditionFactor_VatIneffective).HasColumnName("AdditionFactor_VatIneffective").HasColumnType("decimal(19,4)");
			entity.Property(e => e.AdditionFactorInBaseCurrency_VatIneffective).HasColumnName("AdditionFactorInBaseCurrency_VatIneffective").HasColumnType("decimal(19,4)");
			entity.Property(e => e.NetPriceInBaseCurrency).HasColumnName("NetPriceInBaseCurrency").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Rate).HasColumnName("Rate").HasColumnType("decimal(26,16)");
			entity.Property(e => e.UsedQuantity).HasColumnName("UsedQuantity").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Description).HasColumnName("Description").HasMaxLength(255);
			entity.Property(e => e.DiscountQuotationItemRef).HasColumnName("DiscountQuotationItemRef");
			entity.Property(e => e.ProductPackRef).HasColumnName("ProductPackRef");
			entity.Property(e => e.ProductPackQuantity).HasColumnName("ProductPackQuantity").HasColumnType("decimal(19,4)");
			entity.Property(e => e.IsAggregateDiscountInvoiceItem).HasColumnName("IsAggregateDiscountInvoiceItem");
			entity.Ignore(e => e.IsReadyForProductOrder);

			// NetPrice is computed column - don't map it
		});
	}
}
