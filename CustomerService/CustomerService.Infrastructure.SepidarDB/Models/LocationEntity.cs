namespace CustomerService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for GNR.Location table (Country/Province/City hierarchy)
/// </summary>
internal sealed class LocationEntity
{
	public int LocationId { get; set; }
	public string Title { get; set; } = string.Empty;
	public string? Code { get; set; }
	public string Type { get; set; } = string.Empty;
	public int? Parent { get; set; }

	// Navigation properties
	public LocationEntity? ParentLocation { get; set; }
	public ICollection<LocationEntity> Children { get; set; } = new List<LocationEntity>();
	public ICollection<PartyAddressEntity> Addresses { get; set; } = new List<PartyAddressEntity>();
}
