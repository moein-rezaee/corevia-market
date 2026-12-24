namespace CustomerService.Infrastructure.SepidarDB.Models;

internal sealed class DlEntity
{
    public int DlId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public int Type { get; set; }
    public int Version { get; set; } = 1;
    public int Creator { get; set; } = 1;
    public DateTime CreationDate { get; set; } = DateTime.Now;
    public int LastModifier { get; set; } = 1;
    public DateTime LastModificationDate { get; set; } = DateTime.Now;
    public bool IsActive { get; set; } = true;
}
