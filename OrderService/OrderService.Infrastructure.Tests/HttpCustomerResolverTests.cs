using System.Net;
using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Core;
using Microsoft.Extensions.Logging.Abstractions;
using OrderService.Domain.Ports;
using OrderService.Infrastructure.CustomerResolver;
using Xunit;

namespace OrderService.Infrastructure.Tests;

public sealed class HttpCustomerResolverTests
{
    [Fact]
    public async Task GetOrCreateCustomerAsync_WhenPhoneLookupProviderFails_DoesNotCreateCustomer()
    {
        var restClient = new FakeRestClient
        {
            GetHandler = (_, _, _, _) => throw new HttpRequestFailedException(HttpStatusCode.InternalServerError, "upstream failure")
        };
        var resolver = new HttpCustomerResolver(restClient, NullLogger<HttpCustomerResolver>.Instance);

        var exception = await Assert.ThrowsAsync<CustomerResolutionException>(() =>
            resolver.GetOrCreateCustomerAsync(
                "Ali",
                "Ahmadi",
                "09120000000",
                email: null,
                address: null,
                city: null,
                state: null,
                postalCode: null));

        Assert.Equal("CustomerPhoneLookupUnavailable", exception.Code);
        Assert.Equal(1, restClient.GetCallCount);
        Assert.Equal(0, restClient.PostCallCount);
    }

    [Fact]
    public async Task GetOrCreateCustomerAsync_WhenLookupIsNotFound_CreatesCustomer()
    {
        var restClient = new FakeRestClient
        {
            GetHandler = (_, _, _, _) => throw new HttpRequestFailedException(HttpStatusCode.NotFound, "{}"),
            PostHandler = (_, _, _, _, _) => """{"id":"sepidar-customer-1"}"""
        };
        var resolver = new HttpCustomerResolver(restClient, NullLogger<HttpCustomerResolver>.Instance);

        var result = await resolver.GetOrCreateCustomerAsync(
            "Ali",
            "Ahmadi",
            "09120000000",
            email: null,
            address: "Address",
            city: "Tehran",
            state: "Tehran",
            postalCode: "1111111111");

        Assert.Equal("sepidar-customer-1", result.CustomerId);
        Assert.True(result.WasCreated);
        Assert.Equal(1, restClient.GetCallCount);
        Assert.Equal(1, restClient.PostCallCount);
    }

    // --- Feature 3: customer resolution with a customer-configurable field policy ---

    [Fact]
    public async Task A_national_id_lookup_asks_CustomerService_for_a_direct_exact_match()
    {
        IDictionary<string, string?>? sent = null;
        var restClient = new FakeRestClient
        {
            GetHandler = (_, _, query, _) =>
            {
                sent = query;
                return """{"items":[{"id":"cust-nid","nationalId":"0012345678"}],"totalCount":1}""";
            }
        };
        var resolver = new HttpCustomerResolver(restClient, NullLogger<HttpCustomerResolver>.Instance);

        var id = await resolver.GetCustomerIdByNationalIdAsync("0012345678");

        Assert.Equal("cust-nid", id);
        Assert.Equal("true", sent?["exact"]);
        Assert.Equal("0012345678", sent?["nationalId"]);
    }

    [Fact]
    public async Task GetOrCreateCustomerAsync_WithNationalIdFirstInPolicy_ShortCircuitsBeforePhoneOrEmail()
    {
        var restClient = new FakeRestClient
        {
            GetHandler = (path, _, query, _) =>
                query is not null && query.TryGetValue("nationalId", out var nid) && nid == "0012345678"
                    ? """{"items":[{"id":"cust-nid","nationalId":"0012345678"}],"totalCount":1}"""
                    : throw new InvalidOperationException($"Unexpected lookup call for path={path}")
        };
        var resolver = new HttpCustomerResolver(restClient, NullLogger<HttpCustomerResolver>.Instance);

        var result = await resolver.GetOrCreateCustomerAsync(
            "Ali", "Ahmadi", "09120000000", email: "a@b.com",
            address: null, city: null, state: null, postalCode: null,
            nationalId: "۰۰۱۲۳۴۵۶۷۸", // Persian digits for 0012345678
            customerCode: null,
            lookupFields: [CustomerLookupFieldTokens.NationalId, CustomerLookupFieldTokens.Phone, CustomerLookupFieldTokens.Email]);

        Assert.Equal("cust-nid", result.CustomerId);
        Assert.False(result.WasCreated);
        Assert.Equal(1, restClient.GetCallCount);
    }

    [Fact]
    public async Task GetOrCreateCustomerAsync_SkipsPolicyFieldWithNoValue_FallsThroughToNextField()
    {
        var restClient = new FakeRestClient
        {
            GetHandler = (path, _, _, _) => path.Contains("ByPhone")
                ? """{"id":"cust-phone"}"""
                : throw new InvalidOperationException("Only the Phone lookup should have run")
        };
        var resolver = new HttpCustomerResolver(restClient, NullLogger<HttpCustomerResolver>.Instance);

        var result = await resolver.GetOrCreateCustomerAsync(
            "Ali", "Ahmadi", "09120000000", email: null,
            address: null, city: null, state: null, postalCode: null,
            nationalId: null, customerCode: null,
            lookupFields: [CustomerLookupFieldTokens.NationalId, CustomerLookupFieldTokens.Phone]);

        Assert.Equal("cust-phone", result.CustomerId);
        Assert.False(result.WasCreated);
        Assert.Equal(1, restClient.GetCallCount);
    }

    [Fact]
    public async Task GetOrCreateCustomerAsync_WithMoreThanOneExactMatch_ThrowsAmbiguousInsteadOfPickingOne()
    {
        var restClient = new FakeRestClient
        {
            GetHandler = (_, _, query, _) => query is not null && query.ContainsKey("email")
                ? """{"items":[{"id":"cust-a","email":"a@b.com"},{"id":"cust-b","email":"a@b.com"}],"totalCount":2}"""
                : throw new InvalidOperationException("Unexpected call")
        };
        var resolver = new HttpCustomerResolver(restClient, NullLogger<HttpCustomerResolver>.Instance);

        var exception = await Assert.ThrowsAsync<CustomerResolutionException>(() =>
            resolver.GetOrCreateCustomerAsync(
                "Ali", "Ahmadi", "09120000000", email: "a@b.com",
                address: null, city: null, state: null, postalCode: null,
                lookupFields: [CustomerLookupFieldTokens.Email]));

        Assert.EndsWith("Ambiguous", exception.Code);
        Assert.Equal(0, restClient.PostCallCount);
    }

    [Fact]
    public async Task GetOrCreateCustomerAsync_WhenNoConfiguredFieldMatches_CreatesCustomer()
    {
        var restClient = new FakeRestClient
        {
            GetHandler = (_, _, _, _) => """{"items":[],"totalCount":0}""",
            PostHandler = (_, _, _, _, _) => """{"id":"cust-new"}"""
        };
        var resolver = new HttpCustomerResolver(restClient, NullLogger<HttpCustomerResolver>.Instance);

        var result = await resolver.GetOrCreateCustomerAsync(
            "Ali", "Ahmadi", "09120000000", email: "a@b.com",
            address: null, city: null, state: null, postalCode: null,
            nationalId: "0012345678", customerCode: "C1",
            lookupFields: [CustomerLookupFieldTokens.NationalId, CustomerLookupFieldTokens.CustomerCode, CustomerLookupFieldTokens.Email]);

        Assert.Equal("cust-new", result.CustomerId);
        Assert.True(result.WasCreated);
    }

    [Fact]
    public async Task GetOrCreateCustomerAsync_RejectsSubstringMatchFromCustomerServiceSearch()
    {
        // CustomerService's own Paged search is substring/contains-based - a
        // customer whose national id merely CONTAINS the queried value must
        // not be treated as an exact match.
        var restClient = new FakeRestClient
        {
            GetHandler = (_, _, query, _) =>
                query is not null && query.TryGetValue("nationalId", out var nid) && nid == "123"
                    ? """{"items":[{"id":"cust-partial","nationalId":"00123456"}],"totalCount":1}"""
                    : """{"items":[],"totalCount":0}""",
            PostHandler = (_, _, _, _, _) => """{"id":"cust-new"}"""
        };
        var resolver = new HttpCustomerResolver(restClient, NullLogger<HttpCustomerResolver>.Instance);

        var result = await resolver.GetOrCreateCustomerAsync(
            "Ali", "Ahmadi", "09120000000", email: null,
            address: null, city: null, state: null, postalCode: null,
            nationalId: "123", lookupFields: [CustomerLookupFieldTokens.NationalId]);

        Assert.True(result.WasCreated);
        Assert.Equal("cust-new", result.CustomerId);
    }

    private sealed class FakeRestClient : IHttpRestClient
    {
        public int GetCallCount { get; private set; }
        public int PostCallCount { get; private set; }
        public Func<string, IDictionary<string, string>?, IDictionary<string, string?>?, CancellationToken, string>? GetHandler { get; init; }
        public Func<string, object?, IDictionary<string, string>?, IDictionary<string, string?>?, CancellationToken, string>? PostHandler { get; init; }

        public Task<string> GetAsync(
            string path,
            IDictionary<string, string>? headers = null,
            IDictionary<string, string?>? query = null,
            CancellationToken ct = default)
        {
            GetCallCount++;
            return Task.FromResult(GetHandler?.Invoke(path, headers, query, ct) ?? "{}");
        }

        public Task<string> PostAsync(
            string path,
            object? body = null,
            IDictionary<string, string>? headers = null,
            IDictionary<string, string?>? query = null,
            CancellationToken ct = default)
        {
            PostCallCount++;
            return Task.FromResult(PostHandler?.Invoke(path, body, headers, query, ct) ?? "{}");
        }

        public Task<string> PutAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<string> PatchAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<string> DeleteAsync(string path, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }
}
