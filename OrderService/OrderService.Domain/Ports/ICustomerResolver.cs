namespace OrderService.Domain.Ports;

/// <summary>
/// The deterministic, ordered field-name tokens a caller may pass as
/// <c>lookupFields</c> to <see cref="ICustomerResolver.GetOrCreateCustomerAsync"/>.
/// This must exactly mirror `sync`'s CustomerLookupFieldOrder token spelling
/// (roadmap Feature 3) - sync computes and sends the order, this service only
/// executes it, so the two must never define their own independent priority.
/// </summary>
public static class CustomerLookupFieldTokens
{
    public const string NationalId = "NationalId";
    public const string CustomerCode = "CustomerCode";
    public const string Phone = "Phone";
    public const string Email = "Email";
    public const string Name = "Name";
}

/// <summary>
/// Resolves customer information from CustomerService.
/// Used for order flows to get or create customers.
/// </summary>
public interface ICustomerResolver
{
    /// <summary>
    /// Gets the Sepidar CustomerId for a given phone number.
    /// </summary>
    /// <param name="phoneNumber">User's phone number.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Sepidar CustomerId if found, null otherwise.</returns>
    Task<string?> GetCustomerIdByPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets customer business ID by email.
    /// </summary>
    /// <param name="email">Customer email address.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Customer business ID if found, null otherwise.</returns>
    Task<string?> GetCustomerIdByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets customer business ID by name and phone combination.
    /// Useful for finding existing customers before creating new ones.
    /// </summary>
    /// <param name="firstName">Customer first name.</param>
    /// <param name="lastName">Customer last name.</param>
    /// <param name="phone">Customer phone number.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Customer business ID if found, null otherwise.</returns>
    Task<string?> GetCustomerIdByNameAndPhoneAsync(
        string firstName,
        string lastName,
        string phone,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new customer in Sepidar via CustomerService.
    /// </summary>
    /// <param name="firstName">Customer first name.</param>
    /// <param name="lastName">Customer last name.</param>
    /// <param name="phone">Customer phone number.</param>
    /// <param name="email">Customer email (optional).</param>
    /// <param name="address">Customer address (optional).</param>
    /// <param name="city">Customer city (optional).</param>
    /// <param name="state">Customer state/province (optional).</param>
    /// <param name="postalCode">Customer postal code (optional).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>New customer business ID if created, null otherwise.</returns>
    Task<string?> CreateCustomerAsync(
        string firstName,
        string lastName,
        string phone,
        string? email,
        string? address,
        string? city,
        string? state,
        string? postalCode,
        string? nationalId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets or creates a customer based on incoming order billing info.
    /// </summary>
    /// <param name="firstName">Customer first name.</param>
    /// <param name="lastName">Customer last name.</param>
    /// <param name="phone">Customer phone number.</param>
    /// <param name="email">Customer email (optional).</param>
    /// <param name="address">Customer address (optional).</param>
    /// <param name="city">Customer city (optional).</param>
    /// <param name="state">Customer state/province (optional).</param>
    /// <param name="postalCode">Customer postal code (optional).</param>
    /// <param name="nationalId">Customer national ID (optional, already normalized to digits-only by the caller).</param>
    /// <param name="customerCode">An existing customer's own code, if the source already knows it (optional).</param>
    /// <param name="lookupFields">
    /// Ordered field-name tokens (<see cref="CustomerLookupFieldTokens"/>) to try
    /// in sequence, most-reliable first (roadmap Feature 3: "order/combination
    /// must be deterministic" - this service does not invent its own order).
    /// Null or empty preserves the legacy behavior (email, then phone) for
    /// backward compatibility with callers that don't send a policy yet.
    /// A field token present here whose corresponding value is null/empty is
    /// simply skipped, not treated as an error.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Customer business ID (existing or newly created), null if failed.</returns>
    /// <exception cref="CustomerResolutionException">
    /// Thrown (code <c>CustomerLookupAmbiguous</c>) when a lookup field matches
    /// more than one customer - the roadmap requires a traceable error here,
    /// not a random pick.
    /// </exception>
    Task<(string? CustomerId, bool WasCreated)> GetOrCreateCustomerAsync(
        string firstName,
        string lastName,
        string phone,
        string? email,
        string? address,
        string? city,
        string? state,
        string? postalCode,
        string? nationalId = null,
        string? customerCode = null,
        IReadOnlyList<string>? lookupFields = null,
        CancellationToken cancellationToken = default);
}
