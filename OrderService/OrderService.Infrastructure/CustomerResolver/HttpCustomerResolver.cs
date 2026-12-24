using System.Text.Json;
using System.Net;
using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Core;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Ports;

namespace OrderService.Infrastructure.CustomerResolver;

/// <summary>
/// Resolves and creates customers by calling CustomerService API.
/// Implements ICustomerResolver for order processing flows.
/// Uses <see cref="IHttpRestClient"/> from HttpClientRestExtension.
/// </summary>
internal sealed class HttpCustomerResolver(IHttpRestClient restClient, ILogger<HttpCustomerResolver> logger) : ICustomerResolver
{
	private readonly IHttpRestClient _restClient = restClient;
	private readonly ILogger<HttpCustomerResolver> _logger = logger;
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true
	};

	public async Task<string?> GetCustomerIdByPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(phoneNumber))
		{
			return null;
		}

		try
		{
			_logger.LogDebug("Resolving CustomerId for phone {Phone}", MaskPhone(phoneNumber));

			var json = await _restClient
			    .GetAsync($"v1/api/Customer/ByPhone/{Uri.EscapeDataString(phoneNumber)}", ct: cancellationToken)
			    .ConfigureAwait(false);

			var customerId = TryExtractCustomerId(json);
			if (!string.IsNullOrEmpty(customerId))
			{
				_logger.LogDebug("Resolved CustomerId {CustomerId} for phone {Phone}", customerId, MaskPhone(phoneNumber));
			}
			return customerId;
		}
		catch (HttpRequestFailedException httpEx)
		{
			if (httpEx.StatusCode == HttpStatusCode.NotFound)
			{
				_logger.LogDebug("CustomerService phone lookup returned not found for phone {Phone}", MaskPhone(phoneNumber));
				return null;
			}

			_logger.LogWarning("CustomerService returned {StatusCode} for phone lookup: {Content}",
			    httpEx.StatusCode, httpEx.ResponseBody);
			throw CreateProviderException("phone lookup", "CustomerPhoneLookupUnavailable", httpEx);
		}
		catch (HttpRequestException ex)
		{
			_logger.LogError(ex, "Failed to connect to CustomerService for phone lookup");
			throw CreateProviderException("phone lookup", "CustomerPhoneLookupUnavailable", ex);
		}
		catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
		{
			_logger.LogError(ex, "CustomerService request timed out for phone lookup");
			throw CreateProviderException("phone lookup", "CustomerPhoneLookupUnavailable", ex);
		}
		catch (JsonException ex)
		{
			_logger.LogError(ex, "CustomerService returned an invalid phone lookup response");
			throw CreateProviderException("phone lookup", "CustomerPhoneLookupInvalidResponse", ex);
		}
	}

	public Task<string?> GetCustomerIdByEmailAsync(string email, CancellationToken cancellationToken = default) =>
		FindExactlyOneByFieldAsync("email", email, item => item.Email, "email lookup", "CustomerEmailLookup", cancellationToken);

	/// <summary>
	/// Exact-match national ID lookup (roadmap Feature 3). The value must
	/// already be normalized by the caller (digits-only) - see
	/// <see cref="NormalizeNationalId"/> for the shared contract sync's
	/// CustomerFieldNormalizer mirrors.
	/// </summary>
	public Task<string?> GetCustomerIdByNationalIdAsync(string nationalId, CancellationToken cancellationToken = default) =>
		FindExactlyOneByFieldAsync("nationalId", nationalId, item => item.NationalId, "national ID lookup", "CustomerNationalIdLookup", cancellationToken);

	/// <summary>Exact-match lookup by an existing Sepidar customer code (roadmap Feature 3).</summary>
	public Task<string?> GetCustomerIdByCodeAsync(string code, CancellationToken cancellationToken = default) =>
		FindExactlyOneByFieldAsync("code", code, item => item.Code, "customer code lookup", "CustomerCodeLookup", cancellationToken);

	/// <summary>Exact-match lookup by first+last name together (roadmap Feature 3's single "Name" step). Either part may be omitted.</summary>
	public async Task<string?> GetCustomerIdByNameAsync(string? firstName, string? lastName, CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(firstName) && string.IsNullOrWhiteSpace(lastName))
		{
			return null;
		}

		var query = new Dictionary<string, string?> { ["pageNumber"] = "1", ["pageSize"] = "10", ["exact"] = "true" };
		if (!string.IsNullOrWhiteSpace(firstName)) query["firstName"] = firstName;
		if (!string.IsNullOrWhiteSpace(lastName)) query["lastName"] = lastName;

		var items = await QueryPagedAsync(query, "name lookup", "CustomerNameLookup", cancellationToken).ConfigureAwait(false);
		var matches = items
		    .Where(item =>
		        (string.IsNullOrWhiteSpace(firstName) || string.Equals(item.FirstName?.Trim(), firstName.Trim(), StringComparison.OrdinalIgnoreCase))
		        && (string.IsNullOrWhiteSpace(lastName) || string.Equals(item.LastName?.Trim(), lastName.Trim(), StringComparison.OrdinalIgnoreCase)))
		    .ToList();
		return ResolveSingleMatchOrThrow(matches, "name lookup", "CustomerNameLookup");
	}

	/// <summary>
	/// Fetches a page of candidates for <paramref name="queryParamName"/>/<paramref name="value"/>
	/// and returns the id of the single item whose own <paramref name="fieldSelector"/> value
	/// exactly matches (case-insensitive, trimmed) - CustomerService's own
	/// Paged search is substring-based, so an exact-match filter is required
	/// here rather than trusting the first returned row (fixes a pre-existing
	/// risk: the previous email lookup returned CustomerService's first
	/// substring match unconditionally, without verifying it was the same
	/// email). More than one exact match is a traceable ambiguity error
	/// (roadmap Feature 3), never a silent/random pick.
	/// </summary>
	private async Task<string?> FindExactlyOneByFieldAsync(
	    string queryParamName,
	    string value,
	    Func<CustomerItem, string?> fieldSelector,
	    string operationName,
	    string codePrefix,
	    CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}

		var query = new Dictionary<string, string?>
		{
			[queryParamName] = value,
			["pageNumber"] = "1",
			["pageSize"] = "10",
			// A direct lookup: CustomerService compares for equality in SQL instead of scanning/containment.
			["exact"] = "true"
		};

		var items = await QueryPagedAsync(query, operationName, codePrefix, cancellationToken).ConfigureAwait(false);
		var matches = items
		    .Where(item => string.Equals(fieldSelector(item)?.Trim(), value.Trim(), StringComparison.OrdinalIgnoreCase))
		    .ToList();
		return ResolveSingleMatchOrThrow(matches, operationName, codePrefix);
	}

	private string? ResolveSingleMatchOrThrow(List<CustomerItem> matches, string operationName, string codePrefix)
	{
		if (matches.Count == 0) return null;
		if (matches.Count == 1) return matches[0].Id;

		_logger.LogWarning(
		    "CustomerService {Operation} matched {Count} customers exactly - refusing to pick one at random. CustomerIds: {CustomerIds}",
		    operationName, matches.Count, string.Join(",", matches.Select(m => m.Id)));
		throw new CustomerResolutionException(
		    $"CustomerService {operationName} matched more than one customer; this must be resolved manually, not guessed.",
		    $"{codePrefix}Ambiguous");
	}

	private async Task<List<CustomerItem>> QueryPagedAsync(
	    Dictionary<string, string?> query,
	    string operationName,
	    string codePrefix,
	    CancellationToken cancellationToken)
	{
		try
		{
			var json = await _restClient
			    .GetAsync("v1/api/Customer/Paged", query: query, ct: cancellationToken)
			    .ConfigureAwait(false);

			var result = JsonSerializer.Deserialize<CustomerSearchResult>(json, JsonOptions);
			return result?.Items ?? [];
		}
		catch (HttpRequestFailedException httpEx)
		{
			if (httpEx.StatusCode == HttpStatusCode.NotFound)
			{
				return [];
			}

			_logger.LogWarning("CustomerService returned {StatusCode} for {Operation}: {Content}",
			    httpEx.StatusCode, operationName, httpEx.ResponseBody);
			throw CreateProviderException(operationName, $"{codePrefix}Unavailable", httpEx);
		}
		catch (HttpRequestException ex)
		{
			_logger.LogError(ex, "Failed to connect to CustomerService for {Operation}", operationName);
			throw CreateProviderException(operationName, $"{codePrefix}Unavailable", ex);
		}
		catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
		{
			_logger.LogError(ex, "CustomerService request timed out for {Operation}", operationName);
			throw CreateProviderException(operationName, $"{codePrefix}Unavailable", ex);
		}
		catch (JsonException ex)
		{
			_logger.LogError(ex, "CustomerService returned an invalid response for {Operation}", operationName);
			throw CreateProviderException(operationName, $"{codePrefix}InvalidResponse", ex);
		}
	}

	/// <summary>
	/// National ID normalization contract shared with sync's
	/// CustomerFieldNormalizer.NormalizeNationalId: Persian/Arabic-Indic
	/// digits to ASCII, non-digits stripped, empty result -> null. Applied
	/// defensively here too in case a caller other than sync ever supplies
	/// an un-normalized value.
	/// </summary>
	private static string? NormalizeNationalId(string? value)
	{
		if (string.IsNullOrWhiteSpace(value)) return null;
		var buffer = new char[value.Length];
		var count = 0;
		foreach (var ch in value)
		{
			var digit = ch switch
			{
				>= '0' and <= '9' => ch,
				>= '۰' and <= '۹' => (char)('0' + (ch - '۰')), // Persian digits
				>= '٠' and <= '٩' => (char)('0' + (ch - '٠')), // Arabic-Indic digits
				_ => '\0'
			};
			if (digit != '\0') buffer[count++] = digit;
		}
		return count == 0 ? null : new string(buffer, 0, count);
	}

	public async Task<string?> GetCustomerIdByNameAndPhoneAsync(
	    string firstName,
	    string lastName,
	    string phone,
	    CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(phone))
		{
			return null;
		}

		try
		{
			var query = new Dictionary<string, string?>
			{
				["firstName"] = firstName,
				["lastName"] = lastName,
				["phone"] = phone,
				["pageNumber"] = "1",
				["pageSize"] = "10"
			};

			var json = await _restClient
			    .GetAsync("v1/api/Customer/Paged", query: query, ct: cancellationToken)
			    .ConfigureAwait(false);

			var result = JsonSerializer.Deserialize<CustomerSearchResult>(json, JsonOptions);

			// Find exact match on phone (most reliable)
			return result?.Items?.FirstOrDefault(x => x.Phone == phone)?.Id;
		}
		catch (HttpRequestFailedException httpEx)
		{
			if (httpEx.StatusCode == HttpStatusCode.NotFound)
			{
				_logger.LogDebug("CustomerService name/phone lookup returned not found for phone {Phone}", MaskPhone(phone));
				return null;
			}

			_logger.LogWarning("CustomerService returned {StatusCode} for name/phone lookup: {Content}",
			    httpEx.StatusCode, httpEx.ResponseBody);
			throw CreateProviderException("name/phone lookup", "CustomerNamePhoneLookupUnavailable", httpEx);
		}
		catch (HttpRequestException ex)
		{
			_logger.LogError(ex, "Failed to get customer by name and phone");
			throw CreateProviderException("name/phone lookup", "CustomerNamePhoneLookupUnavailable", ex);
		}
		catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
		{
			_logger.LogError(ex, "CustomerService request timed out for name/phone lookup");
			throw CreateProviderException("name/phone lookup", "CustomerNamePhoneLookupUnavailable", ex);
		}
		catch (JsonException ex)
		{
			_logger.LogError(ex, "CustomerService returned an invalid name/phone lookup response");
			throw CreateProviderException("name/phone lookup", "CustomerNamePhoneLookupInvalidResponse", ex);
		}
	}

	public async Task<string?> CreateCustomerAsync(
	    string firstName,
	    string lastName,
	    string phone,
	    string? email,
	    string? address,
	    string? city,
	    string? state,
	    string? postalCode,
	    string? nationalId = null,
	    CancellationToken cancellationToken = default)
	{
		try
		{
			_logger.LogInformation("Creating new customer with phone {Phone}", MaskPhone(phone));

			var payload = new
			{
				firstName,
				lastName,
				phoneNumber = phone,
				email,
				address,
				city,
				province = state,
				postalCode,
				nationalId = NormalizeNationalId(nationalId),
				companyName = "Individual"
			};

			var json = await _restClient
			    .PostAsync("v1/api/realcustomer", payload, ct: cancellationToken)
			    .ConfigureAwait(false);

			var result = JsonSerializer.Deserialize<CustomerCreateResult>(json, JsonOptions);

			if (!string.IsNullOrEmpty(result?.Id))
			{
				_logger.LogInformation("Created customer with ID {CustomerId}", result.Id);
			}

			return result?.Id;
		}
		catch (HttpRequestFailedException httpEx)
		{
			_logger.LogWarning("Failed to create customer. Status: {Status}, Error: {Error}",
			    httpEx.StatusCode,
			    httpEx.ResponseBody.Length > 200 ? httpEx.ResponseBody[..200] : httpEx.ResponseBody);
			throw CreateProviderException("customer create", "CustomerCreateUnavailable", httpEx);
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Failed to create customer");
			throw CreateProviderException("customer create", "CustomerCreateUnavailable", ex);
		}
	}

	public async Task<(string? CustomerId, bool WasCreated)> GetOrCreateCustomerAsync(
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
	    CancellationToken cancellationToken = default)
	{
		var existingCustomerId = lookupFields is { Count: > 0 }
		    ? await ResolveByPolicyAsync(lookupFields, nationalId, customerCode, phone, email, firstName, lastName, cancellationToken)
		    : await ResolveByLegacyOrderAsync(email, phone, cancellationToken);

		if (!string.IsNullOrEmpty(existingCustomerId))
		{
			_logger.LogDebug("Found existing customer: {CustomerId}", existingCustomerId);
			return (existingCustomerId, false);
		}

		var newCustomerId = await CreateCustomerAsync(
		    firstName, lastName, phone, email,
		    address, city, state, postalCode,
		    nationalId,
		    cancellationToken);

		if (!string.IsNullOrEmpty(newCustomerId))
		{
			return (newCustomerId, true);
		}

		throw new CustomerResolutionException(
		    "CustomerService customer create response did not include a customer id.",
		    "CustomerCreateInvalidResponse");
	}

	/// <summary>
	/// Preserves the exact pre-Feature-3 order (email, then phone) for
	/// callers that don't send a lookup-fields policy yet, so their behavior
	/// is unchanged.
	/// </summary>
	private async Task<string?> ResolveByLegacyOrderAsync(string? email, string? phone, CancellationToken cancellationToken)
	{
		if (!string.IsNullOrWhiteSpace(email))
		{
			var existingByEmail = await GetCustomerIdByEmailAsync(email, cancellationToken).ConfigureAwait(false);
			if (!string.IsNullOrEmpty(existingByEmail)) return existingByEmail;
		}

		if (!string.IsNullOrWhiteSpace(phone))
		{
			var existingByPhone = await GetCustomerIdByPhoneAsync(phone, cancellationToken).ConfigureAwait(false);
			if (!string.IsNullOrEmpty(existingByPhone)) return existingByPhone;
		}

		return null;
	}

	/// <summary>
	/// Tries each field this customer has enabled, in the exact order given
	/// (roadmap Feature 3: sync computes the order, this service only
	/// executes it). Stops at the first field that yields a match; a field
	/// whose corresponding value is missing is skipped, not an error. An
	/// ambiguous match (more than one exact hit) propagates immediately as a
	/// <see cref="CustomerResolutionException"/> rather than falling through
	/// to the next field or to create.
	/// </summary>
	private async Task<string?> ResolveByPolicyAsync(
	    IReadOnlyList<string> lookupFields,
	    string? nationalId,
	    string? customerCode,
	    string? phone,
	    string? email,
	    string? firstName,
	    string? lastName,
	    CancellationToken cancellationToken)
	{
		var normalizedNationalId = NormalizeNationalId(nationalId);
		foreach (var field in lookupFields)
		{
			var match = field switch
			{
				CustomerLookupFieldTokens.NationalId when normalizedNationalId is not null =>
				    await GetCustomerIdByNationalIdAsync(normalizedNationalId, cancellationToken).ConfigureAwait(false),
				CustomerLookupFieldTokens.CustomerCode when !string.IsNullOrWhiteSpace(customerCode) =>
				    await GetCustomerIdByCodeAsync(customerCode, cancellationToken).ConfigureAwait(false),
				CustomerLookupFieldTokens.Phone when !string.IsNullOrWhiteSpace(phone) =>
				    await GetCustomerIdByPhoneAsync(phone, cancellationToken).ConfigureAwait(false),
				CustomerLookupFieldTokens.Email when !string.IsNullOrWhiteSpace(email) =>
				    await GetCustomerIdByEmailAsync(email, cancellationToken).ConfigureAwait(false),
				CustomerLookupFieldTokens.Name when !string.IsNullOrWhiteSpace(firstName) || !string.IsNullOrWhiteSpace(lastName) =>
				    await GetCustomerIdByNameAsync(firstName, lastName, cancellationToken).ConfigureAwait(false),
				_ => null
			};

			if (!string.IsNullOrEmpty(match))
			{
				_logger.LogDebug("Resolved existing customer via lookup field {Field}", field);
				return match;
			}
		}

		return null;
	}

	private static string? TryExtractCustomerId(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return null;
		}

		var direct = JsonSerializer.Deserialize<CustomerByPhoneResponse>(json, JsonOptions);
		if (!string.IsNullOrWhiteSpace(direct?.Id))
		{
			return direct.Id;
		}

		var paged = JsonSerializer.Deserialize<CustomerSearchResult>(json, JsonOptions);
		return paged?.Items?.FirstOrDefault()?.Id;
	}

	private static string MaskPhone(string phone)
	{
		if (string.IsNullOrEmpty(phone) || phone.Length <= 4) return "****";
		return phone[..3] + "****" + phone[^2..];
	}

	private static CustomerResolutionException CreateProviderException(
	    string operation,
	    string code,
	    Exception innerException)
	{
		return new CustomerResolutionException(
		    $"CustomerService {operation} failed; order creation should be retried.",
		    code,
		    innerException);
	}

	private sealed class CustomerSearchResult
	{
		public List<CustomerItem>? Items { get; set; }
		public int TotalCount { get; set; }
	}

	private sealed class CustomerByPhoneResponse
	{
		public string? Id { get; set; }
	}

	private sealed class CustomerItem
	{
		public string Id { get; set; } = string.Empty;
		public string? Phone { get; set; }
		public string? Email { get; set; }
		public string? NationalId { get; set; }
		public string? Code { get; set; }
		public string? FirstName { get; set; }
		public string? LastName { get; set; }
	}

	private sealed class CustomerCreateResult
	{
		public string Id { get; set; } = string.Empty;
	}
}
