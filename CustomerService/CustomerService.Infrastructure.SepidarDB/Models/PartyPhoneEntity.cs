namespace CustomerService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for GNR.PartyPhone table (Sepidar standard)
/// </summary>
internal sealed class PartyPhoneEntity
{
	public int PartyPhoneId { get; set; }
	public int PartyRef { get; set; }
	public int IsMain { get; set; } = 1; // 1 = Main, 0 = Secondary
	public int Type { get; set; } = 1; // 1 = Mobile, 2 = Fixed, etc.
	public string Phone { get; set; } = string.Empty;
	public int Version { get; set; } = 1;

	// Navigation properties
	public PartyEntity? Party { get; set; }
}
