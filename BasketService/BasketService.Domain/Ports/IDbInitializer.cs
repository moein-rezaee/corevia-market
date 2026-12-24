namespace BasketService.Domain.Ports;

/// <summary>
/// Port for database initialization - implemented by Infrastructure layer
/// </summary>
public interface IDbInitializer
{
    /// <summary>
    /// Ensures the database and schema exist
    /// </summary>
    Task InitializeAsync(CancellationToken cancellationToken = default);
}
