using Microsoft.EntityFrameworkCore;
using OrderService.Infrastructure.SepidarDB.Models;

namespace OrderService.Infrastructure.SepidarDB.Outbox;

/// <summary>
/// Points at "CoreviaShared" - a general-purpose, Corevia-owned SQL Server
/// database that is separate from Sepidar's own (its own connection, own
/// data/log files, own recovery model) and not specific to this one
/// mechanism. This table lives under its own "WooOutbox" schema so any other
/// future Corevia-owned reliability table (this service's or another's) can
/// reuse the same physical database under its own schema instead of a new
/// database being provisioned per feature. See
/// docs/specs/woo-quotation-receipt-flow.md, Stage 5: no write transaction
/// of any size or frequency is acceptable against the customer's live
/// Sepidar SQL Server for this mechanism, so this table does not live there.
/// </summary>
internal sealed class QuotationEventOutboxDbContext(DbContextOptions<QuotationEventOutboxDbContext> options) : DbContext(options)
{
	public DbSet<QuotationEventOutboxEntity> QuotationEventOutbox => Set<QuotationEventOutboxEntity>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);

		modelBuilder.Entity<QuotationEventOutboxEntity>(entity =>
		{
			entity.ToTable("QuotationEventOutbox", "WooOutbox");
			entity.HasKey(e => e.QuotationRef);

			entity.Property(e => e.QuotationRef).HasColumnName("QuotationRef");
			entity.Property(e => e.EventId).HasColumnName("EventId");
			entity.Property(e => e.OrderNumber).HasColumnName("OrderNumber");
			entity.Property(e => e.CustomerBusinessId).HasColumnName("CustomerBusinessId").HasMaxLength(200);
			entity.Property(e => e.Description).HasColumnName("Description").HasMaxLength(255);
			entity.Property(e => e.TotalAmount).HasColumnName("TotalAmount").HasColumnType("decimal(19,4)");
			entity.Property(e => e.QuotationDate).HasColumnName("QuotationDate");
			entity.Property(e => e.CreatedAt).HasColumnName("CreatedAt");
			entity.Property(e => e.Attempts).HasColumnName("Attempts");
			entity.Property(e => e.PublishedAt).HasColumnName("PublishedAt");
		});
	}
}
