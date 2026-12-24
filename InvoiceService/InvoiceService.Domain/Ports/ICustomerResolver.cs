namespace InvoiceService.Domain.Ports;

/// <summary>
/// Resolves Sepidar CustomerId from user's phone number.
/// </summary>
public interface ICustomerResolver
{
    /// <summary>
    /// Gets the Sepidar CustomerId for a given phone number.
    /// </summary>
    /// <param name="phoneNumber">User's phone number from JWT claims.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Sepidar CustomerId if found, null otherwise.</returns>
    Task<string?> GetCustomerIdByPhoneAsync(string phoneNumber, CancellationToken cancellationToken);
}
