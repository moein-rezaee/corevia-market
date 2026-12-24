using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Linq;
using BusinessIdExtension.Core;
using CacheExtension.Abstractions;
using CustomerService.Domain.Entities;
using CustomerService.Infrastructure.Sepidar;
using CustomerService.Infrastructure.Cache.Models;
using CustomerService.Infrastructure.Sepidar.Helpers;
using CustomerService.Infrastructure.Sepidar.Mappers;
using CustomerService.Infrastructure.Sepidar.Models;
using ErrorHandling.Core.Exceptions;
using HttpClientRestExtension.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace CustomerService.Infrastructure.Cache;

public sealed class SepidarDataCache
{
    private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ICacheSnapshotService _snapshotCache;
    private readonly ICacheService _cache;
    private readonly SepidarClient _client;
    private readonly ILogger<SepidarDataCache> _logger;
    private readonly TimeSpan _customerTtl;
    private readonly TimeSpan _customerSnapshotTtl;
    private readonly TimeSpan _categoryTtl;
    private readonly TimeSpan _categorySnapshotTtl;
    private readonly TimeSpan _administrativeDivisionsTtl;
    private readonly TimeSpan _administrativeSnapshotTtl;
    private readonly SepidarDivisionTypeOptions _divisionTypes;

    public SepidarDataCache(
        ICacheSnapshotService snapshotCache,
        ICacheService cache,
        SepidarClient client,
        IOptions<SepidarOptions> options,
        ILogger<SepidarDataCache> logger)
    {
        _snapshotCache = snapshotCache;
        _cache = cache;
        _client = client;
        _logger = logger;
        var cacheTtlOptions = options.Value.CacheTtl ?? new SepidarCacheTtlOptions();
        _customerTtl = TimeSpan.FromMinutes(Math.Max(cacheTtlOptions.CustomersMinutes, 1));
        _customerSnapshotTtl = TimeSpan.FromMinutes(Math.Max(
            Math.Max(cacheTtlOptions.CustomersSnapshotMinutes, cacheTtlOptions.CustomersMinutes),
            1));
        _categoryTtl = TimeSpan.FromMinutes(Math.Max(cacheTtlOptions.CategoriesMinutes, 1));
        _categorySnapshotTtl = TimeSpan.FromMinutes(Math.Max(
            Math.Max(cacheTtlOptions.CategoriesSnapshotMinutes, cacheTtlOptions.CategoriesMinutes),
            1));
        _administrativeDivisionsTtl = TimeSpan.FromMinutes(Math.Max(cacheTtlOptions.AdministrativeDivisionsMinutes, 1));
        _administrativeSnapshotTtl = TimeSpan.FromMinutes(Math.Max(
            Math.Max(cacheTtlOptions.AdministrativeDivisionsSnapshotMinutes, cacheTtlOptions.AdministrativeDivisionsMinutes),
            1));
        _divisionTypes = options.Value.DivisionTypes ?? new SepidarDivisionTypeOptions();
    }

    public Task<IReadOnlyCollection<Customer>> GetCustomersAsync(CancellationToken cancellationToken)
        => _snapshotCache.GetOrFetchAsync(BuildCustomerSnapshotRequest(), cancellationToken);

    public async Task<IReadOnlyCollection<Customer>> GetCachedCustomersAsync(CancellationToken cancellationToken)
    {
        var cached = await _cache.GetAsync<IReadOnlyCollection<Customer>>(CacheKeys.Customers, cancellationToken).ConfigureAwait(false);
        if (cached is not null)
        {
            return cached;
        }

        var snapshot = await _cache.GetAsync<IReadOnlyCollection<Customer>>(CacheKeys.CustomersSnapshot, cancellationToken).ConfigureAwait(false);
        if (snapshot is not null)
        {
            _logger.LogDebug("Using snapshot cache for customers (primary cache empty)");
            return snapshot;
        }

        _logger.LogDebug("No cached customers available (neither primary nor snapshot)");
        return Array.Empty<Customer>();
    }

    public Task<IReadOnlyCollection<CustomerCategory>> GetCategoriesAsync(CancellationToken cancellationToken)
        => _snapshotCache.GetOrFetchAsync(BuildCategorySnapshotRequest(), cancellationToken);

    public async Task<(IReadOnlyCollection<Country> Countries, IReadOnlyCollection<Province> Provinces, IReadOnlyCollection<City> Cities)> GetAdministrativeDivisionsAsync(CancellationToken cancellationToken)
    {
        var cache = await _snapshotCache.GetOrFetchAsync(BuildAdministrativeSnapshotRequest(), cancellationToken).ConfigureAwait(false);
        NormalizeAdministrativeDivisions(cache);

        return (cache.Countries, cache.Provinces, cache.Cities);
    }

    public async Task RefreshCustomersAsync(CancellationToken cancellationToken)
    {
        try
        {
            var customers = await _snapshotCache.RefreshAsync(BuildCustomerSnapshotRequest(), cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Customer cache refreshed with {Count} entries", customers.Count);
        }
        catch (ExternalServiceException ex)
        {
            _logger.LogWarning(ex, "Skipping customers cache refresh; serving snapshot");
        }
    }

    public async Task RefreshCategoriesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var categories = await _snapshotCache.RefreshAsync(BuildCategorySnapshotRequest(), cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Customer categories cache refreshed with {Count} entries", categories.Count);
        }
        catch (ExternalServiceException ex)
        {
            _logger.LogWarning(ex, "Skipping categories cache refresh; serving snapshot");
        }
    }

    public async Task RefreshAdministrativeDivisionsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var divisions = await _snapshotCache.RefreshAsync(BuildAdministrativeSnapshotRequest(), cancellationToken).ConfigureAwait(false);
            NormalizeAdministrativeDivisions(divisions);
            _logger.LogInformation(
                "Administrative divisions cache refreshed with {Countries} countries, {Provinces} provinces, {Cities} cities",
                divisions.Countries.Length,
                divisions.Provinces.Length,
                divisions.Cities.Length);
        }
        catch (ExternalServiceException ex)
        {
            _logger.LogWarning(ex, "Skipping administrative divisions refresh; serving snapshot");
        }
    }

    private static void NormalizeAdministrativeDivisions(AdministrativeDivisionsCache cache)
    {
        cache.Countries = cache.Countries.Select(country => country with
        {
            Id = NormalizeBusinessId(country.Id, SepidarBusinessId.Country)
        }).ToArray();

        cache.Provinces = cache.Provinces.Select(province => province with
        {
            Id = NormalizeBusinessId(province.Id, SepidarBusinessId.Province),
            CountryId = NormalizeBusinessId(province.CountryId, SepidarBusinessId.Country)
        }).ToArray();

        cache.Cities = cache.Cities.Select(city => city with
        {
            Id = NormalizeBusinessId(city.Id, SepidarBusinessId.City),
            ProvinceId = NormalizeBusinessId(city.ProvinceId, SepidarBusinessId.Province),
            CountryId = NormalizeBusinessId(city.CountryId, SepidarBusinessId.Country)
        }).ToArray();
    }

    private static string NormalizeBusinessId(string value, Func<int, string> mapProviderId)
    {
        if (Guid.TryParse(value, out _))
        {
            return value;
        }

        return int.TryParse(value, out var providerId)
            ? mapProviderId(providerId)
            : value;
    }

    public async Task<Customer> CreateCustomerAsync(Customer customer, CancellationToken cancellationToken)
    {
        var request = BuildCreateRequest(customer);
        try
        {
            await _client.PostAsync("/v1/api/Customers", request, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestFailedException httpEx)
        {
            var body = httpEx.ResponseBody;
            if (!string.IsNullOrWhiteSpace(body) && TryExtractRemoteError(body, out var remoteMessage))
            {
                _logger.LogError(httpEx, "Failed to create customer in Sepidar. {Message}", remoteMessage);
                throw new ExternalServiceException($"Sepidar error: {remoteMessage}", innerException: httpEx);
            }

            _logger.LogError(httpEx, "Failed to create customer in Sepidar. Payload: {Snippet}", Slice(body));
            throw new ExternalServiceException($"Failed to create customer in Sepidar. Payload: {Slice(body)}", innerException: httpEx);
        }
        catch (Exception ex)
        {
            throw new ExternalServiceException("Failed to create customer in Sepidar.", innerException: ex);
        }

        await RefreshCustomersAsync(cancellationToken).ConfigureAwait(false);
        var customers = await GetCustomersAsync(cancellationToken).ConfigureAwait(false);
        return FindCustomer(customers, customer) ?? throw new ExternalServiceException("Created customer not returned by Sepidar.");
    }

    public async Task<Customer> UpdateCustomerAsync(int providerId, Customer customer, CancellationToken cancellationToken)
    {
        var latest = await GetCustomerByProviderIdAsync(providerId, cancellationToken).ConfigureAwait(false);
        var customerForUpdate = customer;
        if (latest?.Version.HasValue == true)
        {
            customerForUpdate = customerForUpdate with { Version = latest.Version };
        }

        if (string.IsNullOrWhiteSpace(customerForUpdate.Guid) && !string.IsNullOrWhiteSpace(latest?.Guid))
        {
            customerForUpdate = customerForUpdate with { Guid = latest.Guid };
        }

        var request = BuildUpdateRequest(customerForUpdate);
        try
        {
            await _client.PutAsync($"/v1/api/Customers/{providerId}", request, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestFailedException httpEx)
        {
            var body = httpEx.ResponseBody;
            if (!string.IsNullOrWhiteSpace(body) && TryExtractRemoteError(body, out var remoteMessage))
            {
                _logger.LogError(httpEx, "Failed to update customer {CustomerId} in Sepidar. {Message}", providerId, remoteMessage);
                throw new ExternalServiceException($"Sepidar error: {remoteMessage}", innerException: httpEx);
            }

            _logger.LogError(httpEx, "Failed to update customer {CustomerId} in Sepidar. Payload: {Snippet}", providerId, Slice(body));
            throw new ExternalServiceException($"Failed to update customer in Sepidar. Payload: {Slice(body)}", innerException: httpEx);
        }
        catch (Exception ex)
        {
            throw new ExternalServiceException("Failed to update customer in Sepidar.", innerException: ex);
        }

        await RefreshCustomersAsync(cancellationToken).ConfigureAwait(false);
        var customers = await GetCustomersAsync(cancellationToken).ConfigureAwait(false);
        var businessId = SepidarBusinessId.Customer(providerId);
        return customers.FirstOrDefault(c => c.Id == businessId) ?? throw new ExternalServiceException("Updated customer not returned by Sepidar.");
    }

    /// <summary>
    /// Fetches a single customer directly from Sepidar API (bypassing list cache).
    /// This method provides complete customer data including AccountingRemainder fields.
    /// </summary>
    public async Task<Customer?> GetCustomerByProviderIdAsync(int providerId, CancellationToken cancellationToken)
    {
        string? raw = null;
        try
        {
            raw = await _client.GetAsync($"/v1/api/Customers/{providerId}", cancellationToken: cancellationToken).ConfigureAwait(false);
            if (TryExtractRemoteError(raw, out var remoteMessage))
            {
                throw new ExternalServiceException($"Sepidar error: {remoteMessage}");
            }

            using var document = JsonDocument.Parse(raw);
            var payload = ExtractDataNode(document.RootElement);
            var model = JsonSerializer.Deserialize<SepidarCustomerModel>(payload.GetRawText(), SerializerOptions);
            if (model is null)
            {
                return null;
            }

            var categories = await GetCategoriesAsync(cancellationToken).ConfigureAwait(false) ?? Array.Empty<CustomerCategory>();
            var (countries, provinces, cities) = await GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);

            var categoryLookup = categories.ToDictionary(c => c.Id);
            var countryLookup = (countries ?? Array.Empty<Country>()).ToDictionary(c => c.Id);
            var provinceLookup = (provinces ?? Array.Empty<Province>()).ToDictionary(p => p.Id);
            var cityLookup = (cities ?? Array.Empty<City>()).ToDictionary(c => c.Id);

            return SepidarCustomerMapper.ToDomain(model, categoryLookup, cityLookup, provinceLookup, countryLookup);
        }
        catch (HttpRequestFailedException httpEx)
        {
            var body = httpEx.ResponseBody;
            if (!string.IsNullOrWhiteSpace(body) && TryExtractRemoteError(body, out var remoteMessage))
            {
                _logger.LogError(httpEx, "Failed to fetch customer {CustomerId} from Sepidar. {Message}", providerId, remoteMessage);
                throw new ExternalServiceException($"Sepidar error: {remoteMessage}", innerException: httpEx);
            }

            _logger.LogError(httpEx, "Failed to fetch customer {CustomerId} from Sepidar. Payload: {Snippet}", providerId, Slice(body));
            throw new ExternalServiceException($"Failed to fetch customer from Sepidar. Payload: {Slice(body)}", innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch customer {CustomerId} from Sepidar. Payload: {Snippet}", providerId, Slice(raw));
            throw new ExternalServiceException($"Failed to fetch customer from Sepidar. Payload: {Slice(raw)}", innerException: ex);
        }
    }

    private SnapshotCacheRequest<IReadOnlyCollection<Customer>> BuildCustomerSnapshotRequest()
        => new()
        {
            PrimaryKey = CacheKeys.Customers,
            SnapshotKey = CacheKeys.CustomersSnapshot,
            PrimaryTtl = _customerTtl,
            SnapshotTtl = _customerSnapshotTtl,
            ResourceName = "customers",
            Fetch = FetchCustomersAsync
        };

    private SnapshotCacheRequest<IReadOnlyCollection<CustomerCategory>> BuildCategorySnapshotRequest()
        => new()
        {
            PrimaryKey = CacheKeys.Categories,
            SnapshotKey = CacheKeys.CategoriesSnapshot,
            PrimaryTtl = _categoryTtl,
            SnapshotTtl = _categorySnapshotTtl,
            ResourceName = "customer categories",
            Fetch = FetchCategoriesAsync
        };

    private SnapshotCacheRequest<AdministrativeDivisionsCache> BuildAdministrativeSnapshotRequest()
        => new()
        {
            PrimaryKey = CacheKeys.AdministrativeDivisions,
            SnapshotKey = CacheKeys.AdministrativeDivisionsSnapshot,
            PrimaryTtl = _administrativeDivisionsTtl,
            SnapshotTtl = _administrativeSnapshotTtl,
            ResourceName = "administrative divisions",
            Fetch = FetchAdministrativeDivisionsCachedAsync
        };

    private async Task<IReadOnlyCollection<Customer>> FetchCustomersAsync(CancellationToken cancellationToken)
    {
        string? raw = null;
        try
        {
            raw = await _client.GetAsync("/v1/api/Customers", cancellationToken: cancellationToken).ConfigureAwait(false);
            if (TryExtractRemoteError(raw, out var remoteMessage))
            {
                throw new ExternalServiceException($"Sepidar error: {remoteMessage}");
            }
            var customers = JsonSerializer.Deserialize<List<SepidarCustomerModel>>(raw, SerializerOptions) ?? new List<SepidarCustomerModel>();
            var categories = await GetCategoriesAsync(cancellationToken).ConfigureAwait(false) ?? Array.Empty<CustomerCategory>();
            var (countries, provinces, cities) = await GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);

            var countryCollection = countries ?? Array.Empty<Country>();
            var provinceCollection = provinces ?? Array.Empty<Province>();
            var cityCollection = cities ?? Array.Empty<City>();

            var categoryLookup = categories.ToDictionary(c => c.Id);
            var countryLookup = countryCollection.ToDictionary(c => c.Id);
            var provinceLookup = provinceCollection.ToDictionary(p => p.Id);
            var cityLookup = cityCollection.ToDictionary(c => c.Id);

            return customers
                .Select(customer => SepidarCustomerMapper.ToDomain(customer, categoryLookup, cityLookup, provinceLookup, countryLookup))
                .ToArray();
        }
        catch (HttpRequestFailedException httpEx)
        {
            var body = httpEx.ResponseBody;
            if (!string.IsNullOrWhiteSpace(body) && TryExtractRemoteError(body, out var remoteMessage))
            {
                _logger.LogError(httpEx, "Failed to fetch customers from Sepidar. {Message}", remoteMessage);
                throw new ExternalServiceException($"Sepidar error: {remoteMessage}", innerException: httpEx);
            }
            _logger.LogError(httpEx, "Failed to fetch customers from Sepidar. Payload: {Snippet}", Slice(body));
            throw new ExternalServiceException($"Failed to fetch customers from Sepidar. Payload: {Slice(body)}", innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch customers from Sepidar. Payload: {Snippet}", Slice(raw));
            throw new ExternalServiceException($"Failed to fetch customers from Sepidar. Payload: {Slice(raw)}", innerException: ex);
        }
    }

    private async Task<IReadOnlyCollection<CustomerCategory>> FetchCategoriesAsync(CancellationToken cancellationToken)
    {
        string? raw = null;
        try
        {
            raw = await _client.GetAsync("/v1/api/CustomerGroupings", cancellationToken: cancellationToken).ConfigureAwait(false);
            if (TryExtractRemoteError(raw, out var remoteMessage))
            {
                throw new ExternalServiceException($"Sepidar error: {remoteMessage}");
            }
            var categories = JsonSerializer.Deserialize<List<SepidarCustomerCategoryModel>>(raw, SerializerOptions) ?? new List<SepidarCustomerCategoryModel>();
            return categories.Select(SepidarCategoryMapper.ToDomain).ToArray();
        }
        catch (HttpRequestFailedException httpEx)
        {
            var body = httpEx.ResponseBody;
            if (!string.IsNullOrWhiteSpace(body) && TryExtractRemoteError(body, out var remoteMessage))
            {
                _logger.LogError(httpEx, "Failed to fetch categories from Sepidar. {Message}", remoteMessage);
                throw new ExternalServiceException($"Sepidar error: {remoteMessage}", innerException: httpEx);
            }
            _logger.LogError(httpEx, "Failed to fetch categories from Sepidar. Payload: {Snippet}", Slice(body));
            throw new ExternalServiceException($"Failed to fetch categories from Sepidar. Payload: {Slice(body)}", innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch categories from Sepidar. Payload: {Snippet}", Slice(raw));
            throw new ExternalServiceException($"Failed to fetch categories from Sepidar. Payload: {Slice(raw)}", innerException: ex);
        }
    }

    private async Task<AdministrativeDivisionsCache> FetchAdministrativeDivisionsCachedAsync(CancellationToken cancellationToken)
    {
        string? raw = null;
        try
        {
            raw = await _client.GetAsync("/v1/api/AdministrativeDivisions", cancellationToken: cancellationToken).ConfigureAwait(false);
            if (TryExtractRemoteError(raw, out var remoteMessage))
            {
                throw new ExternalServiceException($"Sepidar error: {remoteMessage}");
            }
            // API ممکن است به دو شکل پاسخ دهد:
            // 1) شیء با سه مجموعه Countries/Provinces/Cities (ساختار قدیمی)
            // 2) آرایه‌ی تخت با فیلد Type (1=Country, 2=Province, 3=City)
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                root = ExtractDataNode(root);
                if (TryGetPropertyCaseInsensitive(root, "items", out var itemsNode) && itemsNode.ValueKind == JsonValueKind.Array)
                {
                    root = itemsNode;
                }
                else if (TryGetPropertyCaseInsensitive(root, "value", out var valueNode) && valueNode.ValueKind == JsonValueKind.Array)
                {
                    root = valueNode;
                }
                else if (TryGetPropertyCaseInsensitive(root, "results", out var resultsNode) && resultsNode.ValueKind == JsonValueKind.Array)
                {
                    root = resultsNode;
                }
            }
            // unwrap done above
            if (root.ValueKind == JsonValueKind.Array)
            {
                var (countries, provinces, cities) = ParseFlatAdministrativeDivisions(root, _divisionTypes);
                return new AdministrativeDivisionsCache { Countries = countries.ToArray(), Provinces = provinces.ToArray(), Cities = cities.ToArray() };
            }
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                // تلاش برای ساختارهای مرسوم: { items: [...] } یا ساختار قدیمی
                if (TryGetPropertyCaseInsensitive(root, "items", out var itemsEl) && itemsEl.ValueKind == JsonValueKind.Array)
                {
                    var (countries, provinces, cities) = ParseFlatAdministrativeDivisions(itemsEl, _divisionTypes);
                    return new AdministrativeDivisionsCache { Countries = countries.ToArray(), Provinces = provinces.ToArray(), Cities = cities.ToArray() };
                }

                var divisions = JsonSerializer.Deserialize<SepidarAdministrativeDivisionsModel>(root.GetRawText(), SerializerOptions);
                if (divisions is not null)
                {
                    var countries = SepidarAdministrativeDivisionsMapper.MapCountries(divisions.Countries);
                    var provinces = SepidarAdministrativeDivisionsMapper.MapProvinces(divisions.Provinces);
                    var cities = SepidarAdministrativeDivisionsMapper.MapCities(divisions.Cities);
                    return new AdministrativeDivisionsCache { Countries = countries.ToArray(), Provinces = provinces.ToArray(), Cities = cities.ToArray() };
                }
            }

            // فرمت ناشناخته
            throw new ExternalServiceException("Unrecognized AdministrativeDivisions payload format.");
        }
        catch (HttpRequestFailedException httpEx)
        {
            var body = httpEx.ResponseBody;
            if (!string.IsNullOrWhiteSpace(body) && TryExtractRemoteError(body, out var remoteMessage))
            {
                _logger.LogError(httpEx, "Failed to fetch administrative divisions from Sepidar. {Message}", remoteMessage);
                throw new ExternalServiceException($"Sepidar error: {remoteMessage}", innerException: httpEx);
            }
            _logger.LogError(httpEx, "Failed to fetch administrative divisions from Sepidar. Payload: {Snippet}", Slice(body));
            throw new ExternalServiceException($"Failed to fetch administrative divisions from Sepidar. Payload: {Slice(body)}", innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch administrative divisions from Sepidar. Payload: {Snippet}", Slice(raw));
            throw new ExternalServiceException($"Failed to fetch administrative divisions from Sepidar. Payload: {Slice(raw)}", innerException: ex);
        }
    }

    private static bool TryExtractRemoteError(string json, out string message)
    {
        message = string.Empty;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                // Common shapes: { message }, { error }, { title, detail }, ProblemDetails
                if (doc.RootElement.TryGetProperty("message", out var lower) && lower.ValueKind == JsonValueKind.String)
                {
                    message = lower.GetString() ?? string.Empty;
                    return !string.IsNullOrWhiteSpace(message);
                }
                if (doc.RootElement.TryGetProperty("Message", out var msgProp) && msgProp.ValueKind == JsonValueKind.String)
                {
                    message = msgProp.GetString() ?? string.Empty;
                    return !string.IsNullOrWhiteSpace(message);
                }
                if (doc.RootElement.TryGetProperty("error", out var errProp))
                {
                    if (errProp.ValueKind == JsonValueKind.String)
                    {
                        message = errProp.GetString() ?? string.Empty;
                        return !string.IsNullOrWhiteSpace(message);
                    }
                    if (errProp.ValueKind == JsonValueKind.Object)
                    {
                        if (errProp.TryGetProperty("message", out var em) && em.ValueKind == JsonValueKind.String)
                        {
                            message = em.GetString() ?? string.Empty;
                            return !string.IsNullOrWhiteSpace(message);
                        }
                        if (errProp.TryGetProperty("code", out var ec) && ec.ValueKind == JsonValueKind.String)
                        {
                            message = ec.GetString() ?? string.Empty;
                            return !string.IsNullOrWhiteSpace(message);
                        }
                    }
                }
                if (doc.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                {
                    var detail = doc.RootElement.TryGetProperty("detail", out var det) && det.ValueKind == JsonValueKind.String ? det.GetString() : null;
                    message = string.IsNullOrWhiteSpace(detail) ? title.GetString() ?? string.Empty : $"{title.GetString()} - {detail}";
                    return !string.IsNullOrWhiteSpace(message);
                }
                if (doc.RootElement.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Object)
                {
                    // Aggregate first error messages
                    foreach (var prop in errs.EnumerateObject())
                    {
                        if (prop.Value.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in prop.Value.EnumerateArray())
                            {
                                if (item.ValueKind == JsonValueKind.String)
                                {
                                    message = item.GetString() ?? string.Empty;
                                    if (!string.IsNullOrWhiteSpace(message)) return true;
                                }
                            }
                        }
                    }
                }
            }
        }
        catch
        {
            // Ignore parse errors; upstream handles generic messages.
        }
        return false;
    }

    private static string Slice(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var s = raw!.Trim();
        return s.Length <= 256 ? s : s.Substring(0, 256);
    }
private static (IReadOnlyCollection<Country> Countries, IReadOnlyCollection<Province> Provinces, IReadOnlyCollection<City> Cities)
        ParseFlatAdministrativeDivisions(JsonElement rootArray, SepidarDivisionTypeOptions types)
    {
        var divs = new List<(int Id, string Title, int Type, int? Parent)>();
        foreach (var item in rootArray.EnumerateArray())
        {
            var id = GetInt(item, "DivisionID");
            var title = GetString(item, "Title") ?? string.Empty;
            var type = GetInt(item, "Type");
            int? parent = null;
            if (TryGetPropertyCaseInsensitive(item, "ParentDivisionRef", out var p))
            {
                if (p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var pv)) parent = pv;
                else if (p.ValueKind == JsonValueKind.String && int.TryParse(p.GetString(), out var ps)) parent = ps;
            }
            if (id > 0 && !string.IsNullOrWhiteSpace(title))
            {
                divs.Add((id, title, type, parent));
            }
        }

        var byId = divs.ToDictionary(d => d.Id, d => d);

        int GetAncestorOfType(int? startId, int targetType)
        {
            var cur = startId ?? 0;
            var guard = 0;
            while (cur != 0 && guard++ < 1024)
            {
                if (!byId.TryGetValue(cur, out var dv)) return 0;
                if (dv.Type == targetType) return dv.Id;
                cur = dv.Parent ?? 0;
            }
            return 0;
        }

        var countries = divs
            .Where(d => d.Type == types.Country)
            .Select(d => new Country { Id = SepidarBusinessId.Country(d.Id), Name = d.Title })
            .ToArray();

        var provinces = divs
            .Where(d => d.Type == types.Province)
            .Select(d => new Province
            {
                Id = SepidarBusinessId.Province(d.Id),
                Name = d.Title,
                CountryId = SepidarBusinessId.Country(GetAncestorOfType(d.Parent, types.Country))
            })
            .ToArray();

        var cities = divs
            .Where(d => d.Type == types.City)
            .Select(d => new City
            {
                Id = SepidarBusinessId.City(d.Id),
                Name = d.Title,
                ProvinceId = SepidarBusinessId.Province(GetAncestorOfType(d.Parent, types.Province)),
                CountryId = SepidarBusinessId.Country(GetAncestorOfType(d.Parent, types.Country))
            })
            .ToArray();

        return (countries, provinces, cities);
    }

    private static int GetInt(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            if (TryGetPropertyCaseInsensitive(element, name, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out var val))
                {
                    return val;
                }
                if (prop.ValueKind == JsonValueKind.String)
                {
                    var s = prop.GetString();
                    if (int.TryParse(s, out var parsed)) return parsed;
                }
            }
        }
        return 0;
    }

    private static string? GetString(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            if (TryGetPropertyCaseInsensitive(element, name, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.String)
                {
                    return prop.GetString();
                }
                return prop.ToString();
            }
        }
        return null;
    }

    private static bool TryGetPropertyCaseInsensitive(JsonElement element, string name, out JsonElement prop)
    {
        foreach (var p in element.EnumerateObject())
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                prop = p.Value;
                return true;
            }
        }
        prop = default;
        return false;
    }

    private static Customer? FindCustomer(IReadOnlyCollection<Customer> customers, Customer sample)
    {
        if (!string.IsNullOrWhiteSpace(sample.Guid))
        {
            var match = customers.FirstOrDefault(c => string.Equals(c.Guid, sample.Guid, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }
        }

        if (!string.IsNullOrWhiteSpace(sample.PhoneNumber))
        {
            var match = customers.FirstOrDefault(c => string.Equals(c.PhoneNumber, sample.PhoneNumber, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }
        }

        return customers.FirstOrDefault(c => string.Equals(c.FirstName, sample.FirstName, StringComparison.OrdinalIgnoreCase) && string.Equals(c.LastName, sample.LastName, StringComparison.OrdinalIgnoreCase));
    }

    private static SepidarCustomerCreateRequest BuildCreateRequest(Customer customer)
    {
        var request = new SepidarCustomerCreateRequest
        {
            Guid = string.IsNullOrWhiteSpace(customer.Guid) ? Guid.NewGuid().ToString() : customer.Guid!,
            PhoneNumber = customer.PhoneNumber,
            CustomerType = customer.CustomerType.HasValue ? (int?)customer.CustomerType.Value : null,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            BirthDate = customer.BirthDate,
            NationalId = customer.NationalId,
            EconomicCode = customer.EconomicCode
        };

        foreach (var address in customer.Addresses)
        {
            int? cityRef = null;
            if (!string.IsNullOrWhiteSpace(address.CityId))
            {
                cityRef = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.City, address.CityId);
            }

            request.Addresses.Add(new SepidarCustomerAddressRequest
            {
                Guid = string.IsNullOrWhiteSpace(address.Id) ? Guid.NewGuid().ToString() : address.Id,
                CustomerAddressId = null,
                AddressIdLegacy = null,
                Title = address.Title,
                CityRef = cityRef,
                Address = address.Address,
                PostalCode = address.PostalCode?.Trim(),
                IsMain = address.IsMain
            });
        }

        return request;
    }

    private static SepidarCustomerUpdateRequest BuildUpdateRequest(Customer customer)
    {
        var request = new SepidarCustomerUpdateRequest
        {
            Guid = customer.Guid,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            CustomerType = customer.CustomerType.HasValue ? (int?)customer.CustomerType.Value : null,
            PhoneNumber = customer.PhoneNumber,
            BirthDate = customer.BirthDate,
            NationalId = customer.NationalId,
            EconomicCode = customer.EconomicCode,
            Version = customer.Version
        };

        foreach (var address in customer.Addresses)
        {
            int? addressProviderId = null;
            if (!string.IsNullOrWhiteSpace(address.Id))
            {
                addressProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Address, address.Id);
            }

            int? cityRef = null;
            if (!string.IsNullOrWhiteSpace(address.CityId))
            {
                cityRef = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.City, address.CityId);
            }

            request.Addresses.Add(new SepidarCustomerAddressRequest
            {
                Guid = string.IsNullOrWhiteSpace(address.Id) ? Guid.NewGuid().ToString() : address.Id,
                CustomerAddressId = addressProviderId,
                AddressIdLegacy = addressProviderId,
                Title = address.Title,
                CityRef = cityRef,
                Address = address.Address,
                PostalCode = address.PostalCode?.Trim(),
                IsMain = address.IsMain
            });
        }

        return request;
    }
    private static JsonElement ExtractDataNode(JsonElement element)
    {
        if (TryGetPropertyCaseInsensitive(element, "data", out var data) && data.ValueKind == JsonValueKind.Object)
            return data;
        if (TryGetPropertyCaseInsensitive(element, "value", out var val) && val.ValueKind == JsonValueKind.Object)
            return val;
        if (TryGetPropertyCaseInsensitive(element, "item", out var item) && item.ValueKind == JsonValueKind.Object)
            return item;
        return element;
    }
}
