using BusinessIdExtension.Core;
using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.SepidarDB.Data;
using CustomerService.Infrastructure.SepidarDB.Helpers;
using CustomerService.Infrastructure.SepidarDB.Mappers;
using CustomerService.Infrastructure.SepidarDB.Models;
using ErrorHandling.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using System.Data;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;
using System.Security.Cryptography;
using System.Text;

namespace CustomerService.Infrastructure.SepidarDB.Repositories;

internal sealed class SepidarDbCustomerRepository(
	SepidarDbContext context,
	IOptions<SepidarDbOptions> options,
	ILogger<SepidarDbCustomerRepository> logger,
	SepidarDbWriteCoordinator writeCoordinator) : ICustomerRepository
{
	private readonly SepidarDbContext _context = context;
	private readonly SepidarDbOptions _options = options.Value;
	private readonly ILogger<SepidarDbCustomerRepository> _logger = logger;
	private readonly SepidarDbWriteCoordinator _writeCoordinator = writeCoordinator;

	public async Task<Customer?> GetByIdAsync(string id, CancellationToken cancellationToken)
	{
		var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, id);
		if (providerId is null)
		{
			return null;
		}

		var entity = await _context.Parties
			.Include(p => p.Addresses).ThenInclude(a => a.Location)
			.Include(p => p.Phones)
			.Include(p => p.CustomerGrouping)
			.Where(p => p.PartyId == providerId.Value && p.IsCustomer)
			.FirstOrDefaultAsync(cancellationToken);

		if (entity is null)
		{
			return null;
		}

		var categories = await GetCategoriesAsync(cancellationToken);
		var locations = await GetLocationsAsync(cancellationToken);

		return PartyMapper.ToDomain(entity, categories, locations);
	}

	public async Task<Customer?> GetByPhoneAsync(string phoneNumber, CancellationToken cancellationToken, bool forceRefresh = false)
	{
		if (string.IsNullOrWhiteSpace(phoneNumber))
		{
			return null;
		}

		var normalizedInput = NormalizePhone(phoneNumber);
		var phone = await _context.PartyPhones
		    .Where(p => p.Phone == phoneNumber)
				  .FirstOrDefaultAsync(cancellationToken);

		if (phone is null)
		{
			var phones = await _context.PartyPhones
				.Select(p => new { p.PartyPhoneId, p.PartyRef, p.IsMain, p.Phone })
				.ToListAsync(cancellationToken);

			phone = phones
				.Where(p => IsSamePhone(p.Phone, normalizedInput))
				.OrderByDescending(p => p.IsMain)
				.ThenByDescending(p => p.PartyPhoneId)
				.Select(p => new PartyPhoneEntity
				{
					PartyPhoneId = p.PartyPhoneId,
					PartyRef = p.PartyRef,
					IsMain = p.IsMain,
					Phone = p.Phone
				})
				.FirstOrDefault();
		}

		if (phone is null)
		{
			return null;
		}

		var entity = await _context.Parties
			.Include(p => p.Addresses).ThenInclude(a => a.Location)
			.Include(p => p.Phones)
			.Include(p => p.CustomerGrouping)
			.Where(p => p.PartyId == phone.PartyRef && p.IsCustomer)
			.FirstOrDefaultAsync(cancellationToken);

		if (entity is null)
		{
			return null;
		}

		var categories = await GetCategoriesAsync(cancellationToken);
		var locations = await GetLocationsAsync(cancellationToken);

		return PartyMapper.ToDomain(entity, categories, locations);
	}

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
	{
		return value.StartsWith("0", StringComparison.Ordinal) ? value[1..] : value;
	}

	public async Task<Customer?> GetByEmailAsync(string email, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(email))
		{
			return null;
		}

		var entity = await _context.Parties
			.Include(p => p.Addresses).ThenInclude(a => a.Location)
			.Include(p => p.Phones)
			.Include(p => p.CustomerGrouping)
			.Where(p => p.IsCustomer && p.Email == email)
			.FirstOrDefaultAsync(cancellationToken);

		if (entity is null)
		{
			return null;
		}

		var categories = await GetCategoriesAsync(cancellationToken);
		var locations = await GetLocationsAsync(cancellationToken);

		return PartyMapper.ToDomain(entity, categories, locations);
	}

	public async Task<Customer?> GetByNationalIdAsync(string nationalId, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(nationalId))
		{
			return null;
		}

		var entity = await _context.Parties
			.Include(p => p.Addresses).ThenInclude(a => a.Location)
			.Include(p => p.Phones)
			.Include(p => p.CustomerGrouping)
			.Where(p => p.IsCustomer && p.IdentificationCode == nationalId)
			.FirstOrDefaultAsync(cancellationToken);

		if (entity is null)
		{
			return null;
		}

		var categories = await GetCategoriesAsync(cancellationToken);
		var locations = await GetLocationsAsync(cancellationToken);

		return PartyMapper.ToDomain(entity, categories, locations);
	}

	public async Task<Customer?> GetByNameAsync(
		string firstName,
		string? lastName,
		CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(firstName))
		{
			return null;
		}

		var normalizedFirstName = SepidarText.ToSepidarOrEmpty(firstName);
		var normalizedLastName = SepidarText.ToSepidar(lastName);
		if (string.IsNullOrWhiteSpace(normalizedLastName))
		{
			normalizedLastName = null;
		}
		var entity = await _context.Parties
			.Include(p => p.Addresses).ThenInclude(a => a.Location)
			.Include(p => p.Phones)
			.Include(p => p.CustomerGrouping)
			.Where(p => p.IsCustomer && p.Name == normalizedFirstName && p.LastName == normalizedLastName)
			.FirstOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);

		if (entity is null)
		{
			return null;
		}

		var categories = await GetCategoriesAsync(cancellationToken).ConfigureAwait(false);
		var locations = await GetLocationsAsync(cancellationToken).ConfigureAwait(false);
		return PartyMapper.ToDomain(entity, categories, locations);
	}

	public async Task<PagedResult<Customer>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
	{
		var query = _context.Parties
			.Include(p => p.Addresses).ThenInclude(a => a.Location)
			.Include(p => p.Phones)
			.Include(p => p.CustomerGrouping)
			.Where(p => p.IsCustomer)
			.OrderBy(p => p.PartyId);

		var totalCount = await query.CountAsync(cancellationToken);

		var entities = await query
			.Skip((pageNumber - 1) * pageSize)
			.Take(pageSize)
			.ToListAsync(cancellationToken);

		var categories = await GetCategoriesAsync(cancellationToken);
		var locations = await GetLocationsAsync(cancellationToken);

		var customers = PartyMapper.ToDomain(entities, categories, locations);

		return new PagedResult<Customer>(customers, totalCount, pageNumber, pageSize);
	}

	public async Task<IReadOnlyCollection<Customer>> GetAllAsync(CancellationToken cancellationToken)
	{
		var entities = await _context.Parties
			.Include(p => p.Addresses).ThenInclude(a => a.Location)
			.Include(p => p.Phones)
			.Include(p => p.CustomerGrouping)
			.Where(p => p.IsCustomer)
			.OrderBy(p => p.PartyId)
			.ToListAsync(cancellationToken);

		var categories = await GetCategoriesAsync(cancellationToken);
		var locations = await GetLocationsAsync(cancellationToken);

		return PartyMapper.ToDomain(entities, categories, locations);
	}

	public async Task<IReadOnlyCollection<Customer>> GetCandidatesAsync(
		string? nationalId,
		string? phone,
		string? firstName,
		string? lastName,
		bool exact,
		CancellationToken cancellationToken)
	{
		var nationalIdFilter = string.IsNullOrWhiteSpace(nationalId) ? null : nationalId.Trim();
		var phoneFilter = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
		var firstNameFilter = string.IsNullOrWhiteSpace(firstName) ? null : firstName.Trim();
		var lastNameFilter = string.IsNullOrWhiteSpace(lastName) ? null : lastName.Trim();
		if (nationalIdFilter is null && phoneFilter is null && firstNameFilter is null && lastNameFilter is null)
		{
			return await GetAllAsync(cancellationToken).ConfigureAwait(false);
		}

		// Every given filter narrows the SQL query (the in-memory filter the caller applies afterwards is the same
		// substring test, so the final result is unchanged); the old path loaded and joined every customer for
		// each lookup, which took 3-4 s and sometimes more than the callers' 30 s timeout.
		var query = _context.Parties
			.Include(p => p.Addresses).ThenInclude(a => a.Location)
			.Include(p => p.Phones)
			.Include(p => p.CustomerGrouping)
			.Where(p => p.IsCustomer);
		if (nationalIdFilter is not null)
			query = exact
				? query.Where(p => p.IdentificationCode == nationalIdFilter)
				: query.Where(p => p.IdentificationCode != null && p.IdentificationCode.Contains(nationalIdFilter));
		if (phoneFilter is not null)
			query = query.Where(p => p.Phones.Any(ph => ph.Phone.Contains(phoneFilter)));
		if (firstNameFilter is not null)
			query = exact
				? query.Where(p => p.Name == firstNameFilter)
				: query.Where(p => p.Name != null && p.Name.Contains(firstNameFilter));
		if (lastNameFilter is not null)
			query = exact
				? query.Where(p => p.LastName == lastNameFilter)
				: query.Where(p => p.LastName != null && p.LastName.Contains(lastNameFilter));

		var entities = await query.OrderBy(p => p.PartyId).ToListAsync(cancellationToken).ConfigureAwait(false);
		var categories = await GetCategoriesAsync(cancellationToken).ConfigureAwait(false);
		var locations = await GetLocationsAsync(cancellationToken).ConfigureAwait(false);
		return PartyMapper.ToDomain(entities, categories, locations);
	}

	public async Task<Customer> CreateAsync(Customer customer, CancellationToken cancellationToken)
	{
		var firstName = SepidarText.ToSepidar(customer.FirstName);
		if (string.IsNullOrWhiteSpace(firstName))
		{
			firstName = "مشتری";
		}

		var lastName = SepidarText.ToSepidar(customer.LastName);
		var nationalId = NormalizeNationalId(customer.NationalId);
		customer = customer with { FirstName = firstName, LastName = lastName, NationalId = nationalId };

		var existingByName = await GetByNameAsync(customer.FirstName ?? string.Empty, customer.LastName, cancellationToken)
			.ConfigureAwait(false);
		if (existingByName is not null)
		{
			_logger.LogInformation("Customer with name {FirstName} {LastName} already exists, returning existing customer", customer.FirstName, customer.LastName);
			return existingByName;
		}

		// Check if customer already exists by phone number
		if (!string.IsNullOrWhiteSpace(customer.PhoneNumber))
		{
			var existingByPhone = await GetByPhoneAsync(customer.PhoneNumber, cancellationToken);
			if (existingByPhone is not null)
			{
				_logger.LogInformation("Customer with phone {Phone} already exists, returning existing customer", customer.PhoneNumber);
				return existingByPhone;
			}
		}

		// Check if customer already exists by national ID
		if (!string.IsNullOrWhiteSpace(customer.NationalId))
		{
			var existingByNationalId = await _context.Parties
				.Where(p => p.IdentificationCode == customer.NationalId && p.IsCustomer)
				.FirstOrDefaultAsync(cancellationToken);
			if (existingByNationalId is not null)
			{
				_logger.LogInformation("Customer with national ID {NationalId} already exists", customer.NationalId);
				var categories = await GetCategoriesAsync(cancellationToken);
				var locations = await GetLocationsAsync(cancellationToken);
				return PartyMapper.ToDomain(existingByNationalId, categories, locations);
			}
		}

		var strategy = _context.Database.CreateExecutionStrategy();
		PartyEntity entity = null!;

		try
		{
			await strategy.ExecuteAsync(async () =>
			{
			await using var transaction = await _context.Database
				.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
				.ConfigureAwait(false);

			await _writeCoordinator
				.AcquireWriteLockAsync("SepidarDB:GNR.Party", cancellationToken)
				.ConfigureAwait(false);

			// Re-check under the write lock so concurrent requests cannot create a duplicate party.
			var existingEntity = await _context.Parties
				.Include(p => p.Addresses).ThenInclude(a => a.Location)
				.Include(p => p.Phones)
				.Include(p => p.CustomerGrouping)
				.Where(p => p.IsCustomer && p.Name == firstName && p.LastName == lastName)
				.FirstOrDefaultAsync(cancellationToken)
				.ConfigureAwait(false);
			if (existingEntity is not null)
			{
				entity = existingEntity;
				return;
			}

			var newPartyId = await _writeCoordinator
				.GetNextIdAsync("GNR.Party", "PartyId", cancellationToken)
				.ConfigureAwait(false);

			var now = DateTime.Now;
			var defaultDlRef = await CreateCustomerDlAsync(customer, now, cancellationToken).ConfigureAwait(false);
			entity = new PartyEntity
			{
				PartyId = newPartyId,
				Guid = customer.Guid ?? System.Guid.NewGuid().ToString(),

				// Type: 1 = حقیقی (Real), 2 = حقوقی (Legal)
				Type = customer.CustomerType == CustomerType.LegalCustomer ? 2 : 1,
				SubType = (int)(customer.CustomerType ?? CustomerType.RealCustomer),

				// Name fields
				// The "(2)" name fields of a Sepidar party hold the same text as the primary ones
				// (the party form shows them side by side); they are not an English transliteration.
				Name = firstName,
				LastName = lastName,
				Name_En = firstName,
				LastName_En = lastName,

				// Identification
				IdentificationCode = customer.NationalId,
				EconomicCode = customer.EconomicCode,
				Email = customer.Email,
				BirthDate = customer.BirthDate,

				// Accounting reference (required)
				DLRef = defaultDlRef,

				// Party type flags (customer only)
				IsInBlacklist = false,
				IsVendor = false,
				IsBroker = false,
				IsPurchasingAgent = false,
				IsEmployee = false,
				IsCustomer = true,

				// Customer specific
				DiscountRate = customer.DiscountRate ?? 0,
				CustomerRemaining = customer.AccountingRemainder ?? 0,
				MaximumCredit = customer.CreditRemainder ?? 0,
				// Sepidar's "دسته‌بندی وزارت دارایی": 2 = عادی (Normal, 8,500 of 8,502 customers),
				// 1 = Pos (sale through point-of-sale machines).
				CustomerCategoryForTax = 2,
				HasCredit = false,
				CreditCheckingType = 3, // 3 = بدون بررسی (No check)

				// Audit fields (required per Sepidar)
				Version = 1,
				Creator = 1, // 1 = System/Admin
				CreationDate = now,
				LastModifier = 1,
				LastModificationDate = now
			};

			// Set customer grouping if provided
			if (customer.Category is not null)
			{
				var categoryProviderId = BusinessIdGenerator.TryGetProviderId(
					ProviderNames.Sepidar,
					SepidarEntityNames.Category,
					customer.Category.Id);
				if (categoryProviderId.HasValue)
				{
					entity.CustomerGroupingRef = categoryProviderId.Value;
				}
			}

			// Customer-specific default grouping (for example ItPaj: every site customer belongs
			// to its own group) when the request carries no resolvable category.
			if (entity.CustomerGroupingRef is null && _options.DefaultCustomerGroupingRef is > 0)
			{
				entity.CustomerGroupingRef = _options.DefaultCustomerGroupingRef;
			}

			_context.Parties.Add(entity);
			await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
			await _writeCoordinator.SyncPartyAsync(entity.PartyId, cancellationToken).ConfigureAwait(false);

			var address = customer.Addresses.FirstOrDefault(item => !string.IsNullOrWhiteSpace(item.Address));
			if (address is not null)
			{
				var partyAddressId = await AddAddressAsync(entity.PartyId, address, cancellationToken).ConfigureAwait(false);
				await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
				await _writeCoordinator.SyncPartyAddressAsync(partyAddressId, cancellationToken).ConfigureAwait(false);
			}

			// Add phone number if provided
			if (!string.IsNullOrWhiteSpace(customer.PhoneNumber))
			{
				var partyPhoneId = await AddPhoneAsync(entity.PartyId, customer.PhoneNumber, saveImmediately: false, cancellationToken).ConfigureAwait(false);
				await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
				await _writeCoordinator.SyncPartyPhoneAsync(partyPhoneId, cancellationToken).ConfigureAwait(false);
			}

			await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
			}).ConfigureAwait(false);
		}
		catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
		{
			// Another request may have committed the same customer between the
			// pre-check and this transaction. The losing transaction is rolled back
			// by the using scope; re-read and return the committed customer instead
			// of failing the order sync with SQL error 2601/2627.
			var concurrentCustomer = !string.IsNullOrWhiteSpace(customer.PhoneNumber)
				? await GetByPhoneAsync(customer.PhoneNumber, cancellationToken).ConfigureAwait(false)
				: null;
			concurrentCustomer ??= await GetByNameAsync(
				customer.FirstName ?? string.Empty,
				customer.LastName,
				cancellationToken).ConfigureAwait(false);
			if (concurrentCustomer is not null)
			{
				_logger.LogInformation("Concurrent customer creation detected; returning the committed customer.");
				return concurrentCustomer;
			}

			throw;
		}

		var categoriesDict = await GetCategoriesAsync(cancellationToken).ConfigureAwait(false);
		var locationsDict = await GetLocationsAsync(cancellationToken).ConfigureAwait(false);

		return PartyMapper.ToDomain(entity, categoriesDict, locationsDict);
	}

	private async Task<int> CreateCustomerDlAsync(Customer customer, DateTime now, CancellationToken cancellationToken)
	{
		await _writeCoordinator
			.AcquireWriteLockAsync("SepidarDB:ACC.DL", cancellationToken)
			.ConfigureAwait(false);

		var baseTitle = BuildDlTitle(customer);
		var existingDl = await _context.Dls
			.Where(dl => dl.Title == baseTitle)
			.Select(dl => new { dl.DlId, dl.Type })
			.FirstOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);
		if (existingDl is not null && existingDl.Type == 2)
		{
			_logger.LogInformation("Detail ledger {Title} already exists; reusing DLId {DlId}", baseTitle, existingDl.DlId);
			return existingDl.DlId;
		}

		// ACC.DL has a unique index on Title across all DL types. A non-customer
		// detail ledger may already own the human-readable title, so keep the
		// customer ledger deterministic but unique without exposing identifiers.
		var title = existingDl is null
			? baseTitle
			: $"{baseTitle} ({BuildDlTitleSuffix(customer)})";
		var conflictingTitle = await _context.Dls
			.AnyAsync(dl => dl.Title == title, cancellationToken)
			.ConfigureAwait(false);
		if (conflictingTitle)
		{
			throw new InvalidOperationException("Unable to allocate a unique Sepidar customer detail-ledger title.");
		}

		var dlId = await _writeCoordinator
			.GetNextIdAsync("ACC.DL", "DLId", cancellationToken)
			.ConfigureAwait(false);

		var nextCode = await GetNextCustomerDlCodeAsync(cancellationToken).ConfigureAwait(false);
		var dl = new DlEntity
		{
			DlId = dlId,
			Code = nextCode,
			Title = title,
			TitleEn = title,
			Type = 2,
			Creator = 1,
			CreationDate = now,
			LastModifier = 1,
			LastModificationDate = now,
			Version = 1,
			IsActive = true
		};

		_context.Dls.Add(dl);
		return dlId;
	}

	private async Task<string> GetNextCustomerDlCodeAsync(CancellationToken cancellationToken)
	{
		var customerDlCodes = await _context.Dls
			.Where(dl => dl.Type == 2)
			.Select(dl => dl.Code)
			.ToListAsync(cancellationToken)
			.ConfigureAwait(false);

		// The range is the customer's own numbering (Consul customer-dl-code-min/max); without it the
		// legacy 50000..89999 range is kept.
		var min = _options.CustomerDlCodeMin ?? 50000;
		var max = _options.CustomerDlCodeMax ?? 89999;

		var next = customerDlCodes
			.Select(code => int.TryParse(code, out var value) ? value : 0)
			.Where(value => value >= min && value <= max)
			.DefaultIfEmpty(min - 1)
			.Max() + 1;

		if (next > max)
		{
			throw new InvalidOperationException($"The customer detailed-account code range {min}..{max} is exhausted.");
		}

		return next.ToString();
	}

	private static string BuildDlTitle(Customer customer)
	{
		// Sepidar's convention: first name, then family name.
		var parts = new[] { customer.FirstName, customer.LastName }
			.Where(part => !string.IsNullOrWhiteSpace(part))
			.Select(part => part!.Trim())
			.ToArray();

		return parts.Length == 0 ? "مشتری" : SepidarText.ToSepidarOrEmpty(string.Join(' ', parts));
	}

	private static string BuildDlTitleSuffix(Customer customer)
	{
		var identity = string.Join('|',
			customer.Guid,
			customer.PhoneNumber,
			customer.NationalId,
			customer.Email,
			customer.FirstName,
			customer.LastName);
		var hash = SHA256.HashData(Encoding.UTF8.GetBytes(identity));
		return Convert.ToHexString(hash)[..10];
	}

	private static bool IsUniqueConstraintViolation(DbUpdateException exception)
	{
		for (var current = exception as Exception; current is not null; current = current.InnerException)
		{
			if (current.Message.Contains("2601", StringComparison.OrdinalIgnoreCase) ||
				current.Message.Contains("2627", StringComparison.OrdinalIgnoreCase) ||
				current.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) ||
				current.Message.Contains("duplicate entry", StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// Adds a phone number for a party
	/// </summary>
	private async Task<int> AddPhoneAsync(
		int partyId,
		string phoneNumber,
		bool saveImmediately,
		CancellationToken cancellationToken)
	{
		await _writeCoordinator
			.AcquireWriteLockAsync("SepidarDB:GNR.PartyPhone", cancellationToken)
			.ConfigureAwait(false);

		var partyPhoneId = await _writeCoordinator
			.GetNextIdAsync("GNR.PartyPhone", "PartyPhoneId", cancellationToken)
			.ConfigureAwait(false);

		var phone = new PartyPhoneEntity
		{
			PartyPhoneId = partyPhoneId,
			PartyRef = partyId,
			Phone = phoneNumber,
			IsMain = 1, // 1 = Main
			Type = 2, // Sepidar PartyPhone.Type: 1 = office, 2 = mobile, 3 = other
			Version = 1
		};

		_context.PartyPhones.Add(phone);

		if (saveImmediately)
		{
			await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
			await _writeCoordinator.SyncPartyPhoneAsync(phone.PartyPhoneId, cancellationToken).ConfigureAwait(false);
		}

		return phone.PartyPhoneId;
	}

	/// <summary>
	/// Adds the customer's main address in the shape the shop's other Sepidar integration writes:
	/// "city - address", type 3, main, with the city's location and the postal code.
	/// </summary>
	private async Task<int> AddAddressAsync(int partyId, CustomerAddress address, CancellationToken cancellationToken)
	{
		await _writeCoordinator
			.AcquireWriteLockAsync("SepidarDB:GNR.PartyAddress", cancellationToken)
			.ConfigureAwait(false);

		var partyAddressId = await _writeCoordinator
			.GetNextIdAsync("GNR.PartyAddress", "PartyAddressId", cancellationToken)
			.ConfigureAwait(false);

		var city = SepidarText.ToSepidar(address.CityName);
		var text = SepidarText.ToSepidarOrEmpty(address.Address);
		var fullText = string.IsNullOrWhiteSpace(city) ? text : $"{city} - {text}";
		var locationRef = await ResolveCityLocationAsync(city, SepidarText.ToSepidar(address.ProvinceName), cancellationToken).ConfigureAwait(false);

		_context.PartyAddresses.Add(new PartyAddressEntity
		{
			PartyAddressId = partyAddressId,
			PartyRef = partyId,
			IsMain = 1,
			Type = 3,
			Address = fullText,
			Address_En = fullText,
			LocationRef = locationRef,
			ZipCode = NormalizeNationalId(address.PostalCode),
			Version = 1
		});

		return partyAddressId;
	}

	/// <summary>
	/// Finds the Sepidar city (GNR.Location, type 3) by name. With several homonyms the one inside the
	/// given province wins, then the one that carries a telephone area code (a real city, not a village).
	/// </summary>
	private async Task<int?> ResolveCityLocationAsync(string? city, string? province, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(city))
		{
			return null;
		}

		var cities = await _context.Locations
			.AsNoTracking()
			.Where(location => location.Title == city && location.Type.Trim() == "3")
			.Select(location => new { location.LocationId, location.Code, location.Parent })
			.ToListAsync(cancellationToken)
			.ConfigureAwait(false);
		if (cities.Count == 0)
		{
			return null;
		}

		if (cities.Count == 1)
		{
			return cities[0].LocationId;
		}

		if (!string.IsNullOrWhiteSpace(province))
		{
			var provinceIds = await _context.Locations
				.AsNoTracking()
				.Where(location => location.Title == province && location.Type.Trim() == "2")
				.Select(location => location.LocationId)
				.ToListAsync(cancellationToken)
				.ConfigureAwait(false);
			var inProvince = cities.Where(item => item.Parent.HasValue && provinceIds.Contains(item.Parent.Value)).ToList();
			if (inProvince.Count > 0)
			{
				cities = inProvince;
			}
		}

		return cities
			.OrderByDescending(item => !string.IsNullOrWhiteSpace(item.Code))
			.ThenBy(item => item.LocationId)
			.First()
			.LocationId;
	}

	/// <summary>Persian/Arabic-Indic digits to ASCII, everything else dropped (national id, postal code).</summary>
	private static string? NormalizeNationalId(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}

		var builder = new StringBuilder(value.Length);
		foreach (var character in value)
		{
			if (character is >= '0' and <= '9')
			{
				builder.Append(character);
			}
			else if (character is >= '۰' and <= '۹')
			{
				builder.Append((char)('0' + (character - '۰')));
			}
			else if (character is >= '٠' and <= '٩')
			{
				builder.Append((char)('0' + (character - '٠')));
			}
		}

		return builder.Length == 0 ? null : builder.ToString();
	}

	public async Task<Customer> UpdateAsync(string id, Customer customer, CancellationToken cancellationToken)
	{
		var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, id);
		if (providerId is null)
		{
			throw new NotFoundException("Customer", id);
		}

		var entity = await _context.Parties
			.Where(p => p.PartyId == providerId.Value && p.IsCustomer)
			.FirstOrDefaultAsync(cancellationToken);

		if (entity is null)
		{
			throw new NotFoundException("Customer", id);
		}

		entity.Name = customer.FirstName;
		entity.LastName = customer.LastName;
		entity.IdentificationCode = customer.NationalId;
		entity.EconomicCode = customer.EconomicCode;
		entity.Email = customer.Email;
		entity.BirthDate = customer.BirthDate;
		entity.DiscountRate = customer.DiscountRate;
		entity.CustomerRemaining = customer.AccountingRemainder;
		entity.MaximumCredit = customer.CreditRemainder;
		entity.SubType = (int)(customer.CustomerType ?? CustomerType.RealCustomer);

		// Update audit fields
		entity.LastModifier = 1;
		entity.LastModificationDate = DateTime.Now;
		entity.Version++;

		if (customer.Category is not null)
		{
			var categoryProviderId = BusinessIdGenerator.TryGetProviderId(
				ProviderNames.Sepidar,
				SepidarEntityNames.Category,
				customer.Category.Id);
			if (categoryProviderId.HasValue)
			{
				entity.CustomerGroupingRef = categoryProviderId.Value;
			}
		}

		await _context.SaveChangesAsync(cancellationToken);

		var categories = await GetCategoriesAsync(cancellationToken);
		var locations = await GetLocationsAsync(cancellationToken);

		return PartyMapper.ToDomain(entity, categories, locations);
	}

	public async Task DeleteAsync(string id, CancellationToken cancellationToken)
	{
		var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, id);
		if (providerId is null)
		{
			throw new NotFoundException("Customer", id);
		}

		var entity = await _context.Parties
			.Where(p => p.PartyId == providerId.Value && p.IsCustomer)
			.FirstOrDefaultAsync(cancellationToken);

		if (entity is null)
		{
			throw new NotFoundException("Customer", id);
		}

		_context.Parties.Remove(entity);
		await _context.SaveChangesAsync(cancellationToken);
	}

	private async Task<IReadOnlyDictionary<string, CustomerCategory>> GetCategoriesAsync(CancellationToken cancellationToken)
	{
		var groupings = await _context.Groupings
			.Where(g => g.EntityType != null && g.EntityType.Contains("Party"))
			.ToListAsync(cancellationToken);

		return GroupingMapper.ToDomain(groupings).ToDictionary(c => c.Id);
	}

	private async Task<IReadOnlyDictionary<int, LocationEntity>> GetLocationsAsync(CancellationToken cancellationToken)
	{
		var locations = await _context.Locations.ToListAsync(cancellationToken);
		return locations.ToDictionary(l => l.LocationId);
	}
}
