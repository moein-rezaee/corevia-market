namespace CustomerService.Infrastructure.SepidarDB;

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
    /// SQL statements executed after inserting GNR.Party. Use @Id as the created PartyId.
    /// </summary>
    public string[] PartyStatements { get; set; } = [];

    /// <summary>
    /// SQL statements executed after inserting GNR.PartyPhone. Use @Id as the created PartyPhoneId.
    /// </summary>
    public string[] PartyPhoneStatements { get; set; } = [];

    /// <summary>
    /// SQL statements executed after inserting GNR.PartyAddress. Use @Id as the created PartyAddressId.
    /// </summary>
    public string[] PartyAddressStatements { get; set; } = [];
}
