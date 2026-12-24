using DidarSyncService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DidarSyncService.Infrastructure.Data;

public sealed class DidarSyncDbContext(DbContextOptions<DidarSyncDbContext> options) : DbContext(options)
{
    public DbSet<ProductSnapshot> ProductSnapshots => Set<ProductSnapshot>();
    public DbSet<ProductProjection> ProductProjections => Set<ProductProjection>();
    public DbSet<ProductSyncHistory> ProductSyncHistories => Set<ProductSyncHistory>();
    public DbSet<OrderSyncHistory> OrderSyncHistories => Set<OrderSyncHistory>();
    public DbSet<WebhookHistory> WebhookHistories => Set<WebhookHistory>();
    public DbSet<SyncOutbox> SyncOutboxItems => Set<SyncOutbox>();
    public DbSet<SyncCursor> SyncCursors => Set<SyncCursor>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        var isPostgres = Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;

        ConfigureProductSnapshot(modelBuilder, isPostgres);
        ConfigureProductProjection(modelBuilder, isPostgres);
        ConfigureProductSyncHistory(modelBuilder, isPostgres);
        ConfigureOrderSyncHistory(modelBuilder, isPostgres);
        ConfigureWebhookHistory(modelBuilder, isPostgres);
        ConfigureSyncOutbox(modelBuilder, isPostgres);
        ConfigureSyncCursor(modelBuilder, isPostgres);
    }

    private static void ConfigureProductSnapshot(ModelBuilder modelBuilder, bool isPostgres)
    {
        modelBuilder.Entity<ProductSnapshot>(entity =>
        {
            entity.ToTable("ProductSnapshot", "didar");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Provider).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired().HasConversion<string>().HasDefaultValue(ProductSnapshotStatus.Building);
            entity.Property(e => e.StartedAt).IsRequired().HasDefaultValueSql(GetCurrentTimestampSql(isPostgres));
            entity.Property(e => e.IsActive).HasDefaultValue(false);
            entity.Property(e => e.TotalProducts).HasDefaultValue(0);
            entity.Property(e => e.FailedProducts).HasDefaultValue(0);

            entity.HasIndex(e => new { e.Provider, e.IsActive }).HasDatabaseName("IX_ProductSnapshot_Provider_IsActive");
            entity.HasIndex(e => new { e.Provider, e.Version }).IsUnique().HasDatabaseName("UX_ProductSnapshot_Provider_Version");
            entity.HasIndex(e => new { e.Provider, e.IsActive })
                .IsUnique()
                .HasFilter(isPostgres ? "\"IsActive\" = TRUE" : "[IsActive] = 1")
                .HasDatabaseName("UX_ProductSnapshot_Provider_Active");
        });
    }

    private static void ConfigureProductProjection(ModelBuilder modelBuilder, bool isPostgres)
    {
        modelBuilder.Entity<ProductProjection>(entity =>
        {
            entity.ToTable("ProductProjection", "didar");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Provider).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ProviderProductId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ProviderProductCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ProductTitle).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.StockQuantity).HasColumnType("decimal(18,2)");
            entity.Property(e => e.RegularPrice).HasColumnType("decimal(18,2)");
            entity.Property(e => e.UnitTitle).HasMaxLength(100);
            entity.Property(e => e.CategoryTitle).HasMaxLength(200);
            entity.Property(e => e.ImageUrl).HasMaxLength(1000);
            entity.Property(e => e.Weight).HasColumnType("decimal(18,2)");
            entity.Property(e => e.RawVersionHash).HasMaxLength(128);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);

            entity.HasOne<ProductSnapshot>()
                .WithMany()
                .HasForeignKey(e => e.SnapshotId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_ProductProjection_ProductSnapshot_SnapshotId");

            entity.HasIndex(e => new { e.SnapshotId, e.IsDeleted }).HasDatabaseName("IX_ProductProjection_SnapshotId_IsDeleted");
            entity.HasIndex(e => new { e.Provider, e.ProviderProductCode, e.IsDeleted }).HasDatabaseName("IX_ProductProjection_Provider_Code_IsDeleted");
            entity.HasIndex(e => new { e.SnapshotId, e.ProviderProductCode })
                .IsUnique()
                .HasFilter(isPostgres ? "\"IsDeleted\" = FALSE" : "[IsDeleted] = 0")
                .HasDatabaseName("UX_ProductProjection_Snapshot_Code_Active");
        });
    }

    private static void ConfigureProductSyncHistory(ModelBuilder modelBuilder, bool isPostgres)
    {
        modelBuilder.Entity<ProductSyncHistory>(entity =>
        {
            entity.ToTable("ProductSyncHistory", "didar");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.ProviderProductId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ProviderProductCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.DidarProductId).HasMaxLength(100);
            entity.Property(e => e.ProductTitle).HasMaxLength(500);
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired().HasConversion<string>().HasDefaultValue(ProductSyncStatus.Pending);
            entity.Property(e => e.StockQuantity).HasColumnType("decimal(18,2)");
            entity.Property(e => e.RegularPrice).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Attempt).HasDefaultValue(1);
            entity.Property(e => e.MaxAttempts).HasDefaultValue(3);
            entity.Property(e => e.StartedAt).IsRequired().HasDefaultValueSql(GetCurrentTimestampSql(isPostgres));
            entity.Property(e => e.Source).HasMaxLength(50).HasDefaultValue("BackgroundJob");

            entity.HasOne<ProductSnapshot>()
                .WithMany()
                .HasForeignKey(e => e.SnapshotId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_ProductSyncHistory_ProductSnapshot_SnapshotId");

            entity.HasIndex(e => e.ProviderProductId).HasDatabaseName("IX_ProductSyncHistory_ProviderProductId");
            entity.HasIndex(e => e.ProviderProductCode).HasDatabaseName("IX_ProductSyncHistory_ProviderProductCode");
            entity.HasIndex(e => e.SnapshotId).HasDatabaseName("IX_ProductSyncHistory_SnapshotId");
            entity.HasIndex(e => e.Status).HasDatabaseName("IX_ProductSyncHistory_Status");
            entity.HasIndex(e => e.BatchId).HasDatabaseName("IX_ProductSyncHistory_BatchId");
            entity.HasIndex(e => e.StartedAt).HasDatabaseName("IX_ProductSyncHistory_StartedAt");
        });
    }

    private static void ConfigureOrderSyncHistory(ModelBuilder modelBuilder, bool isPostgres)
    {
        modelBuilder.Entity<OrderSyncHistory>(entity =>
        {
            entity.ToTable("OrderSyncHistory", "didar");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.DidarOrderId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.OrderNumber).HasMaxLength(100);
            entity.Property(e => e.DidarStatus).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired().HasConversion<string>().HasDefaultValue(OrderSyncStatus.Pending);
            entity.Property(e => e.SepidarOrderId).HasMaxLength(100);
            entity.Property(e => e.SepidarInvoiceId).HasMaxLength(100);
            entity.Property(e => e.SepidarCustomerId).HasMaxLength(100);
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Currency).HasMaxLength(10).HasDefaultValue("IRR");
            entity.Property(e => e.Attempt).HasDefaultValue(1);
            entity.Property(e => e.MaxAttempts).HasDefaultValue(3);
            entity.Property(e => e.StartedAt).IsRequired().HasDefaultValueSql(GetCurrentTimestampSql(isPostgres));
            entity.Property(e => e.Source).HasMaxLength(50).HasDefaultValue("BackgroundJob");

            entity.HasIndex(e => e.DidarOrderId).HasDatabaseName("IX_OrderSyncHistory_DidarOrderId");
            entity.HasIndex(e => e.Status).HasDatabaseName("IX_OrderSyncHistory_Status");
            entity.HasIndex(e => e.StartedAt).HasDatabaseName("IX_OrderSyncHistory_StartedAt");
            entity.HasIndex(e => e.BatchId).HasDatabaseName("IX_OrderSyncHistory_BatchId");
            entity.HasIndex(e => new { e.DidarOrderId, e.Status }).HasDatabaseName("IX_OrderSyncHistory_DidarOrderId_Status");
            entity.HasIndex(e => e.DidarOrderId)
                .IsUnique()
                .HasFilter(isPostgres ? "\"Status\" = 'Success'" : "[Status] = 'Success'")
                .HasDatabaseName("UX_OrderSyncHistory_DidarOrderId_Success");
        });
    }

    private static void ConfigureWebhookHistory(ModelBuilder modelBuilder, bool isPostgres)
    {
        modelBuilder.Entity<WebhookHistory>(entity =>
        {
            entity.ToTable("WebhookHistory", "didar");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.Topic).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Source).HasMaxLength(100).IsRequired().HasDefaultValue("Didar");
            entity.Property(e => e.HttpMethod).HasMaxLength(10).IsRequired().HasDefaultValue("POST");
            entity.Property(e => e.Endpoint).HasMaxLength(500).IsRequired();
            entity.Property(e => e.EntityType).HasMaxLength(100);
            entity.Property(e => e.EntityId).HasMaxLength(100);
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired().HasConversion<string>().HasDefaultValue(WebhookProcessingStatus.Received);
            entity.Property(e => e.ProviderAction).HasMaxLength(100);
            entity.Property(e => e.ProviderEntityId).HasMaxLength(100);
            entity.Property(e => e.ReceivedAt).IsRequired().HasDefaultValueSql(GetCurrentTimestampSql(isPostgres));
            entity.Property(e => e.CallerIpAddress).HasMaxLength(50);
            entity.Property(e => e.CallerUserAgent).HasMaxLength(500);
            entity.Property(e => e.WebhookSignature).HasMaxLength(500);

            entity.HasIndex(e => e.ReceivedAt).HasDatabaseName("IX_WebhookHistory_ReceivedAt");
            entity.HasIndex(e => e.Topic).HasDatabaseName("IX_WebhookHistory_Topic");
            entity.HasIndex(e => e.EntityType).HasDatabaseName("IX_WebhookHistory_EntityType");
            entity.HasIndex(e => e.Status).HasDatabaseName("IX_WebhookHistory_Status");
            entity.HasIndex(e => new { e.EntityType, e.EntityId }).HasDatabaseName("IX_WebhookHistory_EntityType_EntityId");
        });
    }

    private static void ConfigureSyncOutbox(ModelBuilder modelBuilder, bool isPostgres)
    {
        modelBuilder.Entity<SyncOutbox>(entity =>
        {
            entity.ToTable("SyncOutbox", "didar");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Type).HasMaxLength(50).IsRequired().HasConversion<string>();
            entity.Property(e => e.Key).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired().HasConversion<string>().HasDefaultValue(SyncOutboxStatus.Pending);
            entity.Property(e => e.NextAttemptAt).IsRequired().HasDefaultValueSql(GetCurrentTimestampSql(isPostgres));
            entity.Property(e => e.CreatedAt).IsRequired().HasDefaultValueSql(GetCurrentTimestampSql(isPostgres));
            entity.Property(e => e.Source).HasMaxLength(100).IsRequired().HasDefaultValue("Unknown");
            entity.Property(e => e.LockOwner).HasMaxLength(200);

            entity.HasIndex(e => new { e.Type, e.Key }).IsUnique().HasDatabaseName("UX_SyncOutbox_Type_Key");
            entity.HasIndex(e => new { e.Status, e.NextAttemptAt }).HasDatabaseName("IX_SyncOutbox_Status_NextAttemptAt");
            entity.HasIndex(e => e.LockedUntil).HasDatabaseName("IX_SyncOutbox_LockedUntil");
        });
    }

    private static void ConfigureSyncCursor(ModelBuilder modelBuilder, bool isPostgres)
    {
        modelBuilder.Entity<SyncCursor>(entity =>
        {
            entity.ToTable("SyncCursor", "didar");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.StringValue).HasMaxLength(500);
            entity.Property(e => e.UpdatedAt).IsRequired().HasDefaultValueSql(GetCurrentTimestampSql(isPostgres));

            entity.HasIndex(e => e.Name).IsUnique().HasDatabaseName("UX_SyncCursor_Name");
        });
    }

    private static string GetCurrentTimestampSql(bool isPostgres) =>
        isPostgres ? "NOW()" : "SYSDATETIMEOFFSET()";
}
