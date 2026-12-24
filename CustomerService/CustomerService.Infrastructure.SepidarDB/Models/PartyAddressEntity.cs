namespace CustomerService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for GNR.PartyAddress table (Sepidar standard)
/// </summary>
internal sealed class PartyAddressEntity
{
	public int PartyAddressId { get; set; }
	public int PartyRef { get; set; }
	public int IsMain { get; set; } = 1; // 1 = Main, 0 = Secondary
	public int Type { get; set; } = 1; // Address type
	public string Address { get; set; } = string.Empty; // Required
	public int? LocationRef { get; set; }
	public string? ZipCode { get; set; }
	public string? BranchCode { get; set; }
	public string Address_En { get; set; } = string.Empty; // Required (column is Adress_En)
	public string? Title { get; set; }
	public decimal? Latitude { get; set; }
	public decimal? Longitude { get; set; }
	public int Version { get; set; } = 1;
	public string? Guid { get; set; }

	// Navigation properties
	public PartyEntity? Party { get; set; }
	public LocationEntity? Location { get; set; }
}
