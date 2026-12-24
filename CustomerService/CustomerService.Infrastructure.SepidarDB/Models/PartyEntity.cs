namespace CustomerService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for GNR.Party table (Sepidar standard)
/// </summary>
internal sealed class PartyEntity
{
	public int PartyId { get; set; }
	public string? Guid { get; set; }

	// Required fields per Sepidar schema
	public int Type { get; set; } = 1; // 1 = حقیقی, 2 = حقوقی
	public int SubType { get; set; } = 1; // Default customer subtype
	public string Name { get; set; } = string.Empty;
	public string? LastName { get; set; }
	public string Name_En { get; set; } = string.Empty; // Required
	public string? LastName_En { get; set; }
	public string? IdentificationCode { get; set; } // کد ملی
	public string? EconomicCode { get; set; } // کد اقتصادی
	public string? RegistrationCode { get; set; } // کد ثبت
	public string? Website { get; set; }
	public string? Email { get; set; }
	public int DLRef { get; set; } // Required - Accounting DL reference

	// Customer/Vendor flags
	public bool IsInBlacklist { get; set; } = false;
	public bool IsVendor { get; set; } = false;
	public int? VendorGroupingRef { get; set; }
	public bool IsBroker { get; set; } = false;
	public int? BrokerGroupingRef { get; set; }
	public decimal? CommissionRate { get; set; }
	public decimal? BrokerOpeningBalance { get; set; }
	public int? BrokerOpeningBalanceType { get; set; }
	public bool IsPurchasingAgent { get; set; } = false;
	public bool IsEmployee { get; set; } = false;
	public bool IsCustomer { get; set; } = true;

	// Customer-specific fields
	public int? SalespersonPartyRef { get; set; }
	public decimal? DiscountRate { get; set; }
	public decimal? MaximumCredit { get; set; }
	public int? CustomerGroupingRef { get; set; }
	public int CustomerCategoryForTax { get; set; } = 1; // Required - 1 = عادی
	public DateTimeOffset? BirthDate { get; set; }
	public DateTimeOffset? MarriageDate { get; set; }
	public bool HasCredit { get; set; } = false;
	public int CreditCheckingType { get; set; } = 3; // 3 = بدون بررسی
	public string? PassportNumber { get; set; }
	public decimal? CustomerRemaining { get; set; }

	// Audit fields (Required per Sepidar)
	public int Version { get; set; } = 1;
	public int Creator { get; set; } = 1; // 1 = System/Admin
	public DateTime CreationDate { get; set; } = DateTime.Now;
	public int LastModifier { get; set; } = 1;
	public DateTime LastModificationDate { get; set; } = DateTime.Now;

	// Navigation properties
	public ICollection<PartyAddressEntity> Addresses { get; set; } = new List<PartyAddressEntity>();
	public ICollection<PartyPhoneEntity> Phones { get; set; } = new List<PartyPhoneEntity>();
	public GroupingEntity? CustomerGrouping { get; set; }
}
