using CatalogService.Infrastructure.SepidarDB.Models;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Infrastructure.SepidarDB.Data;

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

	public DbSet<UnitEntity> Units => Set<UnitEntity>();
	public DbSet<CurrencyEntity> Currencies => Set<CurrencyEntity>();
	public DbSet<StockEntity> Stocks => Set<StockEntity>();
	public DbSet<SaleTypeEntity> SaleTypes => Set<SaleTypeEntity>();
	public DbSet<ItemEntity> Items => Set<ItemEntity>();
	public DbSet<ItemStockSummaryEntity> ItemStockSummaries => Set<ItemStockSummaryEntity>();
	public DbSet<PriceNoteEntity> PriceNotes => Set<PriceNoteEntity>();
	public DbSet<PriceNoteItemEntity> PriceNoteItems => Set<PriceNoteItemEntity>();
	public DbSet<FiscalYearEntity> FiscalYears => Set<FiscalYearEntity>();
	public DbSet<InventoryReceiptEntity> InventoryReceipts => Set<InventoryReceiptEntity>();
	public DbSet<InventoryReceiptItemEntity> InventoryReceiptItems => Set<InventoryReceiptItemEntity>();
	public DbSet<InventoryDeliveryEntity> InventoryDeliveries => Set<InventoryDeliveryEntity>();
	public DbSet<InventoryDeliveryItemEntity> InventoryDeliveryItems => Set<InventoryDeliveryItemEntity>();
	public DbSet<GroupingEntity> Groupings => Set<GroupingEntity>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);

		ConfigureUnit(modelBuilder);
		ConfigureCurrency(modelBuilder);
		ConfigureStock(modelBuilder);
		ConfigureSaleType(modelBuilder);
		ConfigureItem(modelBuilder);
		ConfigureItemStockSummary(modelBuilder);
		ConfigurePriceNote(modelBuilder);
		ConfigurePriceNoteItem(modelBuilder);
		ConfigureFiscalYear(modelBuilder);
		ConfigureInventoryReceipt(modelBuilder);
		ConfigureInventoryReceiptItem(modelBuilder);
		ConfigureInventoryDelivery(modelBuilder);
		ConfigureInventoryDeliveryItem(modelBuilder);
		ConfigureGrouping(modelBuilder);
	}

	private static void ConfigureUnit(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<UnitEntity>(entity =>
		{
			entity.ToTable("Unit", "INV");
			entity.HasKey(e => e.UnitId);

			entity.Property(e => e.UnitId).HasColumnName("UnitID");
			entity.Property(e => e.Title).HasColumnName("Title").HasMaxLength(50);
			entity.Property(e => e.TitleEn).HasColumnName("Title_En").HasMaxLength(50);
			entity.Property(e => e.Version).HasColumnName("Version");
		});
	}

	private static void ConfigureCurrency(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<CurrencyEntity>(entity =>
		{
			entity.ToTable("Currency", "GNR");
			entity.HasKey(e => e.CurrencyId);

			entity.Property(e => e.CurrencyId).HasColumnName("CurrencyID");
			entity.Property(e => e.Title).HasColumnName("Title").HasMaxLength(40);
			entity.Property(e => e.TitleEn).HasColumnName("Title_En").HasMaxLength(40);
			entity.Property(e => e.ExchangeUnit).HasColumnName("ExchangeUnit");
			entity.Property(e => e.PrecisionCount).HasColumnName("PrecisionCount");
			entity.Property(e => e.PrecisionName).HasColumnName("PrecisionName").HasMaxLength(40);
			entity.Property(e => e.PrecisionNameEn).HasColumnName("PrecisionName_En").HasMaxLength(40);
			entity.Property(e => e.Version).HasColumnName("Version");
		});
	}

	private static void ConfigureStock(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<StockEntity>(entity =>
		{
			entity.ToTable("Stock", "INV");
			entity.HasKey(e => e.StockId);

			entity.Property(e => e.StockId).HasColumnName("StockID");
			entity.Property(e => e.Code).HasColumnName("Code");
			entity.Property(e => e.Title).HasColumnName("Title").HasMaxLength(250);
			entity.Property(e => e.TitleEn).HasColumnName("Title_En").HasMaxLength(250);
			entity.Property(e => e.StockClerk).HasColumnName("StockClerk").HasMaxLength(250);
			entity.Property(e => e.Phone).HasColumnName("Phone").HasMaxLength(50);
			entity.Property(e => e.Address).HasColumnName("Address").HasMaxLength(250);
			entity.Property(e => e.AddressEn).HasColumnName("Address_En").HasMaxLength(250);
			entity.Property(e => e.AccountSLRef).HasColumnName("AccountSLRef");
			entity.Property(e => e.IsActive).HasColumnName("IsActive");
			entity.Property(e => e.Version).HasColumnName("Version");
		});
	}

	private static void ConfigureSaleType(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<SaleTypeEntity>(entity =>
		{
			entity.ToTable("SaleType", "SLS");
			entity.HasKey(e => e.SaleTypeId);

			entity.Property(e => e.SaleTypeId).HasColumnName("SaleTypeId");
			entity.Property(e => e.Number).HasColumnName("Number");
			entity.Property(e => e.Title).HasColumnName("Title").HasMaxLength(50);
			entity.Property(e => e.TitleEn).HasColumnName("Title_En").HasMaxLength(50);
			entity.Property(e => e.SaleTypeMarket).HasColumnName("SaleTypeMarket");
			entity.Property(e => e.PartSalesSLRef).HasColumnName("PartSalesSLRef");
			entity.Property(e => e.ServiceSalesSLRef).HasColumnName("ServiceSalesSLRef");
			entity.Property(e => e.PartSalesReturnSLRef).HasColumnName("PartSalesReturnSLRef");
			entity.Property(e => e.ServiceSalesReturnSLRef).HasColumnName("ServiceSalesReturnSLRef");
			entity.Property(e => e.PartSalesDiscountSLRef).HasColumnName("PartSalesDiscountSLRef");
			entity.Property(e => e.ServiceSalesDiscountSLRef).HasColumnName("ServiceSalesDiscountSLRef");
			entity.Property(e => e.SalesAdditionSLRef).HasColumnName("SalesAdditionSLRef");
			entity.Property(e => e.Version).HasColumnName("Version");
		});
	}

	private static void ConfigureItem(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<ItemEntity>(entity =>
		{
			entity.ToTable("Item", "INV");
			entity.HasKey(e => e.ItemId);

			entity.Property(e => e.ItemId).HasColumnName("ItemID");
			entity.Property(e => e.Type).HasColumnName("Type");
			entity.Property(e => e.Code).HasColumnName("Code").HasMaxLength(250);
			entity.Property(e => e.Title).HasColumnName("Title").HasMaxLength(250);
			entity.Property(e => e.TitleEn).HasColumnName("Title_En").HasMaxLength(250);
			entity.Property(e => e.BarCode).HasColumnName("BarCode").HasMaxLength(250);
			entity.Property(e => e.UnitRef).HasColumnName("UnitRef");
			entity.Property(e => e.SecondaryUnitRef).HasColumnName("SecondaryUnitRef");
			entity.Property(e => e.IsUnitRatioConstant).HasColumnName("IsUnitRatioConstant");
			entity.Property(e => e.UnitsRatio).HasColumnName("UnitsRatio");
			entity.Property(e => e.MinimumAmount).HasColumnName("MinimumAmount");
			entity.Property(e => e.MaximumAmount).HasColumnName("MaximumAmount");
			entity.Property(e => e.CanHaveTracing).HasColumnName("CanHaveTracing");
			entity.Property(e => e.TracingCategoryRef).HasColumnName("TracingCategoryRef");
			entity.Property(e => e.IsPricingBasedOnTracing).HasColumnName("IsPricingBasedOnTracing");
			entity.Property(e => e.TaxExempt).HasColumnName("TaxExempt");
			entity.Property(e => e.TaxExemptPurchase).HasColumnName("TaxExemptPurchase");
			entity.Property(e => e.Sellable).HasColumnName("Sellable");
			entity.Property(e => e.DefaultStockRef).HasColumnName("DefaultStockRef");
			entity.Property(e => e.PurchaseGroupRef).HasColumnName("PurchaseGroupRef");
			entity.Property(e => e.SaleGroupRef).HasColumnName("SaleGroupRef");
			entity.Property(e => e.CompoundBarcodeRef).HasColumnName("CompoundBarcodeRef");
			entity.Property(e => e.ItemCategoryRef).HasColumnName("ItemCategoryRef");
			entity.Property(e => e.IsActive).HasColumnName("IsActive");
			entity.Property(e => e.AccountSLRef).HasColumnName("AccountSLRef");
			entity.Property(e => e.TaxRate).HasColumnName("TaxRate").HasColumnType("decimal(19,4)");
			entity.Property(e => e.DutyRate).HasColumnName("DutyRate").HasColumnType("decimal(19,4)");
			entity.Property(e => e.CodingGroupRef).HasColumnName("CodingGroupRef");
			entity.Property(e => e.SerialTracking).HasColumnName("SerialTracking");
			entity.Property(e => e.Weight).HasColumnName("Weight").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Volume).HasColumnName("Volume").HasColumnType("decimal(19,4)");
			entity.Property(e => e.IranCode).HasColumnName("IranCode").HasMaxLength(250);
			entity.Property(e => e.Version).HasColumnName("Version");

			// Navigation relationships
			entity.HasOne(e => e.PrimaryUnit)
				.WithMany()
				.HasForeignKey(e => e.UnitRef)
				.OnDelete(DeleteBehavior.NoAction);

			entity.HasOne(e => e.SecondaryUnit)
				.WithMany()
				.HasForeignKey(e => e.SecondaryUnitRef)
				.OnDelete(DeleteBehavior.NoAction);

			entity.HasOne(e => e.SaleGroup)
				.WithMany(g => g.SaleGroupItems)
				.HasForeignKey(e => e.SaleGroupRef)
				.OnDelete(DeleteBehavior.NoAction);

			entity.HasOne(e => e.CodingGroup)
				.WithMany(g => g.CodingGroupItems)
				.HasForeignKey(e => e.CodingGroupRef)
				.OnDelete(DeleteBehavior.NoAction);

			entity.HasOne(e => e.PurchaseGroup)
				.WithMany(g => g.PurchaseGroupItems)
				.HasForeignKey(e => e.PurchaseGroupRef)
				.OnDelete(DeleteBehavior.NoAction);
		});
	}

	private static void ConfigurePriceNote(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<PriceNoteEntity>(entity =>
		{
			entity.ToTable("PriceNote", "SLS");
			entity.HasKey(e => e.PriceNoteId);

			entity.Property(e => e.PriceNoteId).HasColumnName("PriceNoteID");
			entity.Property(e => e.Date).HasColumnName("Date");
			entity.Property(e => e.Title).HasColumnName("Title").HasMaxLength(50);
			entity.Property(e => e.TitleEn).HasColumnName("Title_En").HasMaxLength(50);
			entity.Property(e => e.Version).HasColumnName("Version");
		});
	}

	private static void ConfigurePriceNoteItem(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<PriceNoteItemEntity>(entity =>
		{
			entity.ToTable("PriceNoteItem", "SLS");
			entity.HasKey(e => e.PriceNoteItemId);

			entity.Property(e => e.PriceNoteItemId).HasColumnName("PriceNoteItemID");
			entity.Property(e => e.PriceNoteRef).HasColumnName("PriceNoteRef");
			entity.Property(e => e.SaleTypeRef).HasColumnName("SaleTypeRef");
			entity.Property(e => e.ItemRef).HasColumnName("ItemRef");
			entity.Property(e => e.UnitRef).HasColumnName("UnitRef");
			entity.Property(e => e.Fee).HasColumnName("Fee").HasColumnType("decimal(19,4)");
			entity.Property(e => e.CurrencyRef).HasColumnName("CurrencyRef");
			entity.Property(e => e.Discount).HasColumnName("Discount").HasColumnType("decimal(5,2)");
			entity.Property(e => e.CanChangeInvoiceFee).HasColumnName("CanChangeInvoiceFee");
			entity.Property(e => e.CanChangeInvoiceDiscount).HasColumnName("CanChangeInvoiceDiscount");
			entity.Property(e => e.AdditionRate).HasColumnName("AdditionRate").HasColumnType("decimal(5,2)");
			entity.Property(e => e.TracingRef).HasColumnName("TracingRef");
			entity.Property(e => e.CustomerGroupingRef).HasColumnName("CustomerGroupingRef");
			entity.Property(e => e.LowerMargin).HasColumnName("LowerMargin").HasColumnType("decimal(19,4)");
			entity.Property(e => e.UpperMargin).HasColumnName("UpperMargin").HasColumnType("decimal(19,4)");

			// Navigation relationships
			entity.HasOne(e => e.SaleType)
				.WithMany()
				.HasForeignKey(e => e.SaleTypeRef)
				.OnDelete(DeleteBehavior.NoAction);

			entity.HasOne(e => e.Item)
				.WithMany()
				.HasForeignKey(e => e.ItemRef)
				.OnDelete(DeleteBehavior.NoAction);

			entity.HasOne(e => e.Unit)
				.WithMany()
				.HasForeignKey(e => e.UnitRef)
				.OnDelete(DeleteBehavior.NoAction);

			entity.HasOne(e => e.Currency)
				.WithMany()
				.HasForeignKey(e => e.CurrencyRef)
				.OnDelete(DeleteBehavior.NoAction);

			entity.HasOne(e => e.CustomerGrouping)
				.WithMany()
				.HasForeignKey(e => e.CustomerGroupingRef)
				.OnDelete(DeleteBehavior.NoAction);

			entity.HasOne(e => e.PriceNote)
				.WithMany()
				.HasForeignKey(e => e.PriceNoteRef)
				.OnDelete(DeleteBehavior.NoAction);
		});
	}

	private static void ConfigureItemStockSummary(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<ItemStockSummaryEntity>(entity =>
		{
			entity.ToTable("ItemStockSummary", "INV");
			entity.HasKey(e => e.ItemStockSummaryId);

			entity.Property(e => e.ItemStockSummaryId).HasColumnName("ItemStockSummaryID");
			entity.Property(e => e.ItemRef).HasColumnName("ItemRef");
			entity.Property(e => e.StockRef).HasColumnName("StockRef");
			entity.Property(e => e.Quantity).HasColumnName("Quantity").HasColumnType("decimal(19,4)");
			entity.Property(e => e.Version).HasColumnName("Version");
		});
	}

	private static void ConfigureFiscalYear(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<FiscalYearEntity>(entity =>
		{
			entity.ToTable("FiscalYear", "FMK");
			entity.HasKey(e => e.FiscalYearId);

			entity.Property(e => e.FiscalYearId).HasColumnName("FiscalYearId");
			entity.Property(e => e.Title).HasColumnName("Title").HasMaxLength(10);
			entity.Property(e => e.TitleEn).HasColumnName("Title_En").HasMaxLength(10);
			entity.Property(e => e.StartDate).HasColumnName("StartDate");
			entity.Property(e => e.EndDate).HasColumnName("EndDate");
			entity.Property(e => e.Status).HasColumnName("Status");
			entity.Property(e => e.Version).HasColumnName("Version");
		});
	}

	private static void ConfigureInventoryReceipt(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<InventoryReceiptEntity>(entity =>
		{
			entity.ToTable("InventoryReceipt", "INV");
			entity.HasKey(e => e.InventoryReceiptId);

			entity.Property(e => e.InventoryReceiptId).HasColumnName("InventoryReceiptID");
			entity.Property(e => e.IsReturn).HasColumnName("IsReturn");
			entity.Property(e => e.StockRef).HasColumnName("StockRef");
			entity.Property(e => e.Date).HasColumnName("Date");
			entity.Property(e => e.FiscalYearRef).HasColumnName("FiscalYearRef");
		});
	}

	private static void ConfigureInventoryReceiptItem(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<InventoryReceiptItemEntity>(entity =>
		{
			entity.ToTable("InventoryReceiptItem", "INV");
			entity.HasKey(e => e.InventoryReceiptItemId);

			entity.Property(e => e.InventoryReceiptItemId).HasColumnName("InventoryReceiptItemID");
			entity.Property(e => e.InventoryReceiptRef).HasColumnName("InventoryReceiptRef");
			entity.Property(e => e.IsReturn).HasColumnName("IsReturn");
			entity.Property(e => e.ItemRef).HasColumnName("ItemRef");
			entity.Property(e => e.Quantity).HasColumnName("Quantity").HasColumnType("decimal(19,4)");

			entity.HasOne(e => e.InventoryReceipt)
				.WithMany()
				.HasForeignKey(e => e.InventoryReceiptRef)
				.OnDelete(DeleteBehavior.NoAction);
		});
	}

	private static void ConfigureInventoryDelivery(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<InventoryDeliveryEntity>(entity =>
		{
			entity.ToTable("InventoryDelivery", "INV");
			entity.HasKey(e => e.InventoryDeliveryId);

			entity.Property(e => e.InventoryDeliveryId).HasColumnName("InventoryDeliveryID");
			entity.Property(e => e.IsReturn).HasColumnName("IsReturn");
			entity.Property(e => e.StockRef).HasColumnName("StockRef");
			entity.Property(e => e.Date).HasColumnName("Date");
			entity.Property(e => e.FiscalYearRef).HasColumnName("FiscalYearRef");
		});
	}

	private static void ConfigureInventoryDeliveryItem(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<InventoryDeliveryItemEntity>(entity =>
		{
			entity.ToTable("InventoryDeliveryItem", "INV");
			entity.HasKey(e => e.InventoryDeliveryItemId);

			entity.Property(e => e.InventoryDeliveryItemId).HasColumnName("InventoryDeliveryItemID");
			entity.Property(e => e.InventoryDeliveryRef).HasColumnName("InventoryDeliveryRef");
			entity.Property(e => e.IsReturn).HasColumnName("IsReturn");
			entity.Property(e => e.ItemRef).HasColumnName("ItemRef");
			entity.Property(e => e.Quantity).HasColumnName("Quantity").HasColumnType("decimal(19,4)");

			entity.HasOne(e => e.InventoryDelivery)
				.WithMany()
				.HasForeignKey(e => e.InventoryDeliveryRef)
				.OnDelete(DeleteBehavior.NoAction);
		});
	}

	private static void ConfigureGrouping(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<GroupingEntity>(entity =>
		{
			entity.ToTable("Grouping", "GNR");
			entity.HasKey(e => e.GroupingId);

			entity.Property(e => e.GroupingId).HasColumnName("GroupingID");
			entity.Property(e => e.EntityType).HasColumnName("EntityType").HasMaxLength(1000);
			entity.Property(e => e.Code).HasColumnName("Code").HasMaxLength(400);
			entity.Property(e => e.FullCode).HasColumnName("FullCode").HasMaxLength(400);
			entity.Property(e => e.Title).HasColumnName("Title").HasMaxLength(400);
			entity.Property(e => e.TitleEn).HasColumnName("Title_En").HasMaxLength(400);
			entity.Property(e => e.MaximumCredit).HasColumnName("MaximumCredit").HasColumnType("decimal(19,4)");
			entity.Property(e => e.HasCredit).HasColumnName("HasCredit");
			entity.Property(e => e.CreditCheckingType).HasColumnName("CreditCheckingType");
			entity.Property(e => e.Version).HasColumnName("Version");
			entity.Property(e => e.CalculationFormulaRef).HasColumnName("CalculationFormulaRef");
			entity.Property(e => e.ParentGroupRef).HasColumnName("ParentGroupRef");
		});
	}
}
