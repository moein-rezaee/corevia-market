namespace OrderService.Infrastructure.SepidarDB;

public sealed class SepidarDbCounterSyncOptions
{
    /// <summary>
    /// Executes configured counter synchronization SQL after direct Sepidar DB inserts.
    /// Keep enabled in production when ServiceProvider:DefaultProvider=SepidarDB.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Throws when Enabled=true and the entity has no configured statements. Use this after the customer's
    /// Sepidar counter table/procedure is identified to prevent unsafe direct DB writes.
    /// </summary>
    public bool RequireConfiguredStatements { get; set; }

    public int AppLockTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// SQL statements executed after inserting SLS.Quotation. Use @Id as QuotationId and @Number as Number.
    /// </summary>
    public string[] QuotationStatements { get; set; } = [];

    /// <summary>
    /// SQL statements executed after inserting SLS.QuotationItem rows. Use @Id as the highest created QuotationItemID.
    /// </summary>
    public string[] QuotationItemStatements { get; set; } = [];
}
