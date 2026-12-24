namespace CustomerService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for GNR.Grouping table (Customer Categories)
/// </summary>
internal sealed class GroupingEntity
{
	public int GroupingId { get; set; }
	public string Title { get; set; } = string.Empty;
	public string? Code { get; set; }
	public string? EntityType { get; set; }

	// Navigation properties
	public ICollection<PartyEntity> Parties { get; set; } = new List<PartyEntity>();
}
