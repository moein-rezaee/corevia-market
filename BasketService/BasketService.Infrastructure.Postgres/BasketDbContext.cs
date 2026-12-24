using BasketService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BasketService.Infrastructure.Postgres;

public sealed class BasketDbContext : DbContext
{
    public BasketDbContext(DbContextOptions<BasketDbContext> options)
        : base(options)
    {
    }

    public DbSet<Basket> Baskets => Set<Basket>();
    public DbSet<BasketItem> BasketItems => Set<BasketItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Basket>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.UserId).IsRequired().HasMaxLength(256);
            builder.Property(x => x.Status).IsRequired();
            builder.Property(x => x.CreatedAt).IsRequired();
            builder.Property(x => x.UpdatedAt).IsRequired();
            
            // PaymentMethod و DeliveryMethod به صورت int در دیتابیس ذخیره میشن
            builder.Property(x => x.PaymentMethod)
                .HasConversion<int?>()
                .HasColumnName("PaymentMethod");
            
            builder.Property(x => x.DeliveryMethod)
                .HasConversion<int?>()
                .HasColumnName("DeliveryMethod");
            
            builder.HasMany(x => x.Items)
                .WithOne(x => x.Basket)
                .HasForeignKey(x => x.BasketId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BasketItem>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Quantity).IsRequired();
            builder.HasIndex(x => new { x.BasketId, x.ItemId, x.SaleTypeId, x.UnitId })
                .IsUnique();
        });

        base.OnModelCreating(modelBuilder);
    }
}
