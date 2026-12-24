using System.Linq;
using BusinessIdExtension.Core;
using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.Cache;
using ErrorHandling.Core.Exceptions;
using Microsoft.Extensions.Logging;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;
using System.Text;

namespace CustomerService.Infrastructure.Sepidar;

internal sealed class SepidarCustomerRepository : ICustomerRepository
{
	// Opportunistic single-customer hydration (balance/AccountingRemainder) must never block
	// a caller longer than this, even when explicitly requested via forceRefresh/fresh=true.
	private static readonly TimeSpan HydrationBudget = TimeSpan.FromSeconds(4);

	private readonly SepidarDataCache _dataCache;
	private readonly ILogger<SepidarCustomerRepository> _logger;

	public SepidarCustomerRepository(SepidarDataCache dataCache, ILogger<SepidarCustomerRepository> logger)
	{
		_dataCache = dataCache;
		_logger = logger;
	}

	public async Task<Customer?> GetByIdAsync(string id, CancellationToken cancellationToken)
	{
		// Read from cached list to find customer
		var customers = await _dataCache.GetCustomersAsync(cancellationToken).ConfigureAwait(false);
		var cached = customers.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase));

		if (cached is null)
		{
			return null;
		}

		// If AccountingRemainder is null, opportunistically fetch full customer data from Sepidar
		// (list endpoint doesn't include balance fields), bounded so it never blocks the caller.
		if (cached.AccountingRemainder is null)
		{
			var fullCustomer = await TryHydrateWithBudgetAsync(cached, cancellationToken).ConfigureAwait(false);
			if (fullCustomer is not null)
			{
				return fullCustomer;
			}
		}

		return cached;
	}

	public async Task<Customer?> GetByPhoneAsync(string phoneNumber, CancellationToken cancellationToken, bool forceRefresh = false)
	{
		if (string.IsNullOrWhiteSpace(phoneNumber))
		{
			return null;
		}

		// Do NOT eagerly refresh the entire customer list here: RefreshCustomersAsync re-pulls Sepidar's
		// full customer list and has no bound of its own, so on a large tenant it can take minutes --
		// turning every profile-page load (which defaults to fresh=true) into a multi-minute stall,
		// well past any frontend/gateway request timeout. A single customer's fresh balance is fetched
		// below via the already-bounded TryHydrateWithBudgetAsync (targeted by-provider-id lookup).

		// Read from cached list to find customer
		var customers = await _dataCache.GetCustomersAsync(cancellationToken).ConfigureAwait(false);
		var normalizedInput = NormalizePhone(phoneNumber);

		var matches = customers
		    .Where(c => IsSamePhone(c.PhoneNumber, normalizedInput) || c.Phones.Any(p => IsSamePhone(p.Number, normalizedInput)))
		    .ToList();

		var cached = matches
		    .OrderByDescending(c => c.Version ?? int.MinValue)
		    .ThenByDescending(c => TryGetCustomerProviderId(c.Id) ?? int.MinValue)
		    .ThenByDescending(c => c.Addresses.Count)
		    .FirstOrDefault();

		if (cached is null)
		{
			return null;
		}

		// Per contract: the default fresh=false path is a cache-backed lookup for synchronous
		// consumers (Basket checkout, InvoiceService customer resolution) and must not perform
		// full Sepidar customer hydration. Only fresh=true callers may pay that cost.
		if (forceRefresh && cached.AccountingRemainder is null)
		{
			var fullCustomer = await TryHydrateWithBudgetAsync(cached, cancellationToken).ConfigureAwait(false);
			if (fullCustomer is not null)
			{
				return fullCustomer;
			}
		}

		return cached;
	}

	/// <summary>
	/// Attempts full Sepidar customer hydration (balance) within <see cref="HydrationBudget"/>.
	/// Falls back to null (caller keeps cached data) if it fails or exceeds the budget, so a slow
	/// or unavailable Sepidar single-customer endpoint never blocks the caller beyond that budget.
	/// </summary>
	private async Task<Customer?> TryHydrateWithBudgetAsync(Customer cached, CancellationToken cancellationToken)
	{
		var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, cached.Id);
		if (providerId is null)
		{
			return null;
		}

		using var budgetCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		budgetCts.CancelAfter(HydrationBudget);

		try
		{
			return await _dataCache.GetCustomerByProviderIdAsync(providerId.Value, budgetCts.Token).ConfigureAwait(false);
		}
		catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
		{
			_logger.LogWarning(
				"Sepidar customer hydration for {CustomerId} exceeded the {BudgetSeconds}s budget; returning cached version",
				cached.Id, HydrationBudget.TotalSeconds);
			return null;
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Failed to fetch full customer data for {CustomerId}, returning cached version", cached.Id);
			return null;
		}
	}

	private static int? TryGetCustomerProviderId(string? businessId)
	    => string.IsNullOrWhiteSpace(businessId)
	        ? null
	        : BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, businessId!);

	private static bool IsSamePhone(string? rawPhone, string normalizedInput)
	{
		if (string.IsNullOrWhiteSpace(rawPhone) || string.IsNullOrWhiteSpace(normalizedInput))
		{
			return false;
		}

		var normalizedCandidate = NormalizePhone(rawPhone);
		if (string.IsNullOrWhiteSpace(normalizedCandidate))
		{
			return false;
		}

		return string.Equals(normalizedCandidate, normalizedInput, StringComparison.Ordinal) ||
		       string.Equals(StripLeadingZero(normalizedCandidate), StripLeadingZero(normalizedInput), StringComparison.Ordinal);
	}

	private static string NormalizePhone(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return string.Empty;
		}

		var sb = new StringBuilder(value.Length);
		foreach (var ch in value)
		{
			if (char.IsDigit(ch))
			{
				sb.Append(NormalizeDigit(ch));
			}
		}

		var digits = sb.ToString();
		if (digits.StartsWith("98", StringComparison.Ordinal))
		{
			digits = "0" + digits[2..];
		}

		return digits;
	}

	private static char NormalizeDigit(char ch)
	{
		return ch switch
		{
			>= '\u06F0' and <= '\u06F9' => (char)('0' + (ch - '\u06F0')),
			>= '\u0660' and <= '\u0669' => (char)('0' + (ch - '\u0660')),
			_ => ch
		};
	}

	private static string StripLeadingZero(string value)
	    => value.StartsWith("0", StringComparison.Ordinal) ? value[1..] : value;

	public async Task<Customer?> GetByEmailAsync(string email, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(email))
		{
			return null;
		}

		var customers = await _dataCache.GetCustomersAsync(cancellationToken).ConfigureAwait(false);
		return customers.FirstOrDefault(c => string.Equals(c.Email?.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase));
	}

	public async Task<Customer?> GetByNationalIdAsync(string nationalId, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(nationalId))
		{
			return null;
		}

		var customers = await _dataCache.GetCustomersAsync(cancellationToken).ConfigureAwait(false);
		return customers.FirstOrDefault(c => string.Equals(c.NationalId?.Trim(), nationalId.Trim(), StringComparison.OrdinalIgnoreCase));
	}

	public async Task<Customer?> GetByNameAsync(string firstName, string? lastName, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(firstName))
		{
			return null;
		}

		var customers = await _dataCache.GetCustomersAsync(cancellationToken).ConfigureAwait(false);
		var normalizedFirstName = firstName.Trim();
		var normalizedLastName = string.IsNullOrWhiteSpace(lastName) ? null : lastName.Trim();
		return customers.FirstOrDefault(c =>
			string.Equals(c.FirstName?.Trim(), normalizedFirstName, StringComparison.OrdinalIgnoreCase) &&
			string.Equals(c.LastName?.Trim(), normalizedLastName, StringComparison.OrdinalIgnoreCase));
	}

	public async Task<PagedResult<Customer>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
	{
		var customers = await _dataCache.GetCustomersAsync(cancellationToken).ConfigureAwait(false);
		var total = customers.Count;
		var skip = (pageNumber - 1) * pageSize;
		var items = customers.Skip(skip).Take(pageSize).ToArray();
		return new PagedResult<Customer>(items, pageNumber, pageSize, total);
	}

	public async Task<IReadOnlyCollection<Customer>> GetAllAsync(CancellationToken cancellationToken)
	{
		var customers = await _dataCache.GetCustomersAsync(cancellationToken).ConfigureAwait(false);
		return customers;
	}

	public async Task<Customer> CreateAsync(Customer customer, CancellationToken cancellationToken)
	{
		try
		{
			return await _dataCache.CreateCustomerAsync(customer, cancellationToken).ConfigureAwait(false);
		}
		finally
		{
			await _dataCache.RefreshCustomersAsync(cancellationToken).ConfigureAwait(false);
		}
	}

	public async Task<Customer> UpdateAsync(string id, Customer customer, CancellationToken cancellationToken)
	{
		try
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, id);
			if (providerId is null)
			{
				throw new BadRequestException("Invalid customer id.", "invalid_customer_id");
			}

			return await _dataCache.UpdateCustomerAsync(providerId.Value, customer, cancellationToken).ConfigureAwait(false);
		}
		finally
		{
			await _dataCache.RefreshCustomersAsync(cancellationToken).ConfigureAwait(false);
		}
	}

	public Task DeleteAsync(string id, CancellationToken cancellationToken)
	{
		_logger.LogWarning("Sepidar API does not support deleting customers. Requested Id: {Id}", id);
		throw new BadRequestException("Customer deletion is not supported by Sepidar API.", "customer_deletion_not_supported");
	}
}
