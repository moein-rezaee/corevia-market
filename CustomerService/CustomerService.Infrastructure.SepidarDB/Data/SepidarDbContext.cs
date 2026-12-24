using CustomerService.Infrastructure.SepidarDB.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CustomerService.Infrastructure.SepidarDB.Data;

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

	public DbSet<PartyEntity> Parties => Set<PartyEntity>();
	public DbSet<PartyAddressEntity> PartyAddresses => Set<PartyAddressEntity>();
	public DbSet<PartyPhoneEntity> PartyPhones => Set<PartyPhoneEntity>();
	public DbSet<GroupingEntity> Groupings => Set<GroupingEntity>();
	public DbSet<LocationEntity> Locations => Set<LocationEntity>();
	public DbSet<DlEntity> Dls => Set<DlEntity>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);

		ConfigureParty(modelBuilder);
		ConfigurePartyAddress(modelBuilder);
		ConfigurePartyPhone(modelBuilder);
		ConfigureGrouping(modelBuilder);
		ConfigureLocation(modelBuilder);
		ConfigureDl(modelBuilder);
	}

	private static void ConfigureParty(ModelBuilder modelBuilder)
	{
		// Sepidar stores these fields as SQL datetime (without an offset), while
		// the Corevia domain exposes nullable DateTimeOffset values. Without an
		// explicit converter SqlClient attempts to read datetime as DateTimeOffset
		// and Customer/Paged fails with InvalidCastException.
		var sepidarDateTimeConverter = new ValueConverter<DateTimeOffset?, DateTime?>(
			value => value.HasValue ? value.Value.DateTime : null,
			value => value.HasValue ? new DateTimeOffset(value.Value, TimeSpan.Zero) : null);

		modelBuilder.Entity<PartyEntity>(entity =>
		{
			entity.ToTable("Party", "GNR");
			entity.HasKey(e => e.PartyId);

			entity.Property(e => e.PartyId).HasColumnName("PartyId");
			entity.Property(e => e.Guid).HasColumnName("Guid").HasMaxLength(36);

			// Required type fields
			entity.Property(e => e.Type).HasColumnName("Type").IsRequired();
			entity.Property(e => e.SubType).HasColumnName("SubType").IsRequired();

			// Name fields
			entity.Property(e => e.Name).HasColumnName("Name").HasMaxLength(250).IsRequired();
			entity.Property(e => e.LastName).HasColumnName("LastName").HasMaxLength(250);
			entity.Property(e => e.Name_En).HasColumnName("Name_En").HasMaxLength(250).IsRequired();
			entity.Property(e => e.LastName_En).HasColumnName("LastName_En").HasMaxLength(250);

			// Identification fields
			entity.Property(e => e.IdentificationCode).HasColumnName("IdentificationCode").HasMaxLength(40);
			entity.Property(e => e.EconomicCode).HasColumnName("EconomicCode").HasMaxLength(40);
			entity.Property(e => e.RegistrationCode).HasColumnName("RegistrationCode").HasMaxLength(40);
			entity.Property(e => e.Website).HasColumnName("Website").HasMaxLength(250);
			entity.Property(e => e.Email).HasColumnName("Email").HasMaxLength(250);
			entity.Property(e => e.PassportNumber).HasColumnName("PassportNumber").HasMaxLength(9);

			// Accounting reference (required)
			entity.Property(e => e.DLRef).HasColumnName("DLRef").IsRequired();

			// Party type flags
			entity.Property(e => e.IsInBlacklist).HasColumnName("IsInBlacklist").IsRequired();
			entity.Property(e => e.IsVendor).HasColumnName("IsVendor").IsRequired();
			entity.Property(e => e.VendorGroupingRef).HasColumnName("VendorGroupingRef");
			entity.Property(e => e.IsBroker).HasColumnName("IsBroker").IsRequired();
			entity.Property(e => e.BrokerGroupingRef).HasColumnName("BrokerGroupingRef");
			entity.Property(e => e.CommissionRate).HasColumnName("CommissionRate").HasPrecision(5, 2);
			entity.Property(e => e.BrokerOpeningBalance).HasColumnName("BrokerOpeningBalance").HasPrecision(19, 4);
			entity.Property(e => e.BrokerOpeningBalanceType).HasColumnName("BrokerOpeningBalanceType");
			entity.Property(e => e.IsPurchasingAgent).HasColumnName("IsPurchasingAgent").IsRequired();
			entity.Property(e => e.IsEmployee).HasColumnName("IsEmployee").IsRequired();
			entity.Property(e => e.IsCustomer).HasColumnName("IsCustomer").IsRequired();

			// Customer specific fields
			entity.Property(e => e.SalespersonPartyRef).HasColumnName("SalespersonPartyRef");
			entity.Property(e => e.DiscountRate).HasColumnName("DiscountRate").HasPrecision(13, 10);
			entity.Property(e => e.MaximumCredit).HasColumnName("MaximumCredit").HasPrecision(19, 4);
			entity.Property(e => e.CustomerGroupingRef).HasColumnName("CustomerGroupingRef");
			entity.Property(e => e.CustomerCategoryForTax).HasColumnName("CustomerCategoryForTax").IsRequired();
			entity.Property(e => e.BirthDate)
				.HasColumnName("BirthDate")
				.HasConversion(sepidarDateTimeConverter);
			entity.Property(e => e.MarriageDate)
				.HasColumnName("MarriageDate")
				.HasConversion(sepidarDateTimeConverter);
			entity.Property(e => e.HasCredit).HasColumnName("HasCredit").IsRequired();
			entity.Property(e => e.CreditCheckingType).HasColumnName("CreditCheckingType").IsRequired();
			entity.Property(e => e.CustomerRemaining).HasColumnName("CustomerRemaining").HasPrecision(19, 4);
			// Quantity credit fields are not present in some Sepidar DB schemas; omit mapping to keep inserts compatible.

			// Audit fields (all required per Sepidar)
			entity.Property(e => e.Version).HasColumnName("Version").IsRequired();
			entity.Property(e => e.Creator).HasColumnName("Creator").IsRequired();
			entity.Property(e => e.CreationDate).HasColumnName("CreationDate").IsRequired();
			entity.Property(e => e.LastModifier).HasColumnName("LastModifier").IsRequired();
			entity.Property(e => e.LastModificationDate).HasColumnName("LastModificationDate").IsRequired();

			entity.HasMany(e => e.Addresses)
		  .WithOne(a => a.Party)
		  .HasForeignKey(a => a.PartyRef)
		  .OnDelete(DeleteBehavior.NoAction);

			entity.HasMany(e => e.Phones)
		  .WithOne(p => p.Party)
		  .HasForeignKey(p => p.PartyRef)
		  .OnDelete(DeleteBehavior.NoAction);

			entity.HasOne(e => e.CustomerGrouping)
		  .WithMany(g => g.Parties)
		  .HasForeignKey(e => e.CustomerGroupingRef)
		  .OnDelete(DeleteBehavior.NoAction);
		});
	}

	private static void ConfigurePartyAddress(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<PartyAddressEntity>(entity =>
		{
			entity.ToTable("PartyAddress", "GNR");
			entity.HasKey(e => e.PartyAddressId);

			entity.Property(e => e.PartyAddressId).HasColumnName("PartyAddressId");
			entity.Property(e => e.PartyRef).HasColumnName("PartyRef").IsRequired();
			entity.Property(e => e.IsMain).HasColumnName("IsMain").IsRequired();
			entity.Property(e => e.Type).HasColumnName("Type").IsRequired();
			entity.Property(e => e.Address).HasColumnName("Address").HasMaxLength(400).IsRequired();
			entity.Property(e => e.LocationRef).HasColumnName("LocationRef");
			entity.Property(e => e.ZipCode).HasColumnName("ZipCode").HasMaxLength(40);
			entity.Property(e => e.BranchCode).HasColumnName("BranchCode").HasMaxLength(40);
			entity.Property(e => e.Address_En).HasColumnName("Adress_En").HasMaxLength(400).IsRequired(); // Note: typo in schema
			entity.Property(e => e.Title).HasColumnName("Title").HasMaxLength(250);
			entity.Property(e => e.Latitude).HasColumnName("Latitude").HasPrecision(12, 9);
			entity.Property(e => e.Longitude).HasColumnName("Longitude").HasPrecision(12, 9);
			entity.Property(e => e.Version).HasColumnName("Version").IsRequired();
			entity.Property(e => e.Guid).HasColumnName("Guid").HasMaxLength(36);

			entity.HasOne(e => e.Location)
		  .WithMany(l => l.Addresses)
		  .HasForeignKey(e => e.LocationRef)
		  .OnDelete(DeleteBehavior.NoAction);
		});
	}

	private static void ConfigurePartyPhone(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<PartyPhoneEntity>(entity =>
		{
			entity.ToTable("PartyPhone", "GNR");
			entity.HasKey(e => e.PartyPhoneId);

			entity.Property(e => e.PartyPhoneId).HasColumnName("PartyPhoneId");
			entity.Property(e => e.PartyRef).HasColumnName("PartyRef").IsRequired();
			entity.Property(e => e.IsMain).HasColumnName("IsMain").IsRequired();
			entity.Property(e => e.Type).HasColumnName("Type").IsRequired();
			entity.Property(e => e.Phone).HasColumnName("Phone").HasMaxLength(20).IsRequired();
			entity.Property(e => e.Version).HasColumnName("Version").IsRequired();
		});
	}

	private static void ConfigureGrouping(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<GroupingEntity>(entity =>
		{
			entity.ToTable("Grouping", "GNR");
			entity.HasKey(e => e.GroupingId);

			entity.Property(e => e.GroupingId).HasColumnName("GroupingID");
			entity.Property(e => e.Title).HasColumnName("Title").HasMaxLength(400);
			entity.Property(e => e.Code).HasColumnName("Code").HasMaxLength(400);
			entity.Property(e => e.EntityType).HasColumnName("EntityType").HasMaxLength(100);
		});
	}

	private static void ConfigureDl(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<DlEntity>(entity =>
		{
			entity.ToTable("DL", "ACC");
			entity.HasKey(e => e.DlId);
			entity.Property(e => e.DlId).HasColumnName("DLId");
			entity.Property(e => e.Code).HasColumnName("Code").HasMaxLength(40).IsRequired();
			entity.Property(e => e.Title).HasColumnName("Title").HasMaxLength(250).IsRequired();
			entity.Property(e => e.TitleEn).HasColumnName("Title_En").HasMaxLength(250).IsRequired();
			entity.Property(e => e.Type).HasColumnName("Type").IsRequired();
			entity.Property(e => e.Version).HasColumnName("Version").IsRequired();
			entity.Property(e => e.Creator).HasColumnName("Creator").IsRequired();
			entity.Property(e => e.CreationDate).HasColumnName("CreationDate").IsRequired();
			entity.Property(e => e.LastModifier).HasColumnName("LastModifier").IsRequired();
			entity.Property(e => e.LastModificationDate).HasColumnName("LastModificationDate").IsRequired();
			entity.Property(e => e.IsActive).HasColumnName("IsActive").IsRequired();
		});
	}

	private static void ConfigureLocation(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<LocationEntity>(entity =>
		{
			entity.ToTable("Location", "GNR");
			entity.HasKey(e => e.LocationId);

			entity.Property(e => e.LocationId).HasColumnName("LocationId");
			entity.Property(e => e.Title).HasColumnName("Title").HasMaxLength(250);
			entity.Property(e => e.Code).HasColumnName("Code").HasMaxLength(50);
			entity.Property(e => e.Type).HasColumnName("Type").HasMaxLength(50);
			entity.Property(e => e.Parent).HasColumnName("Parent");

			entity.HasOne(e => e.ParentLocation)
		  .WithMany(e => e.Children)
		  .HasForeignKey(e => e.Parent)
		  .OnDelete(DeleteBehavior.NoAction);
		});
	}
}
