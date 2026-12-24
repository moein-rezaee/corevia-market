using System.Net;
using System.Text;
using System.Text.Json;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DidarSyncService.Infrastructure.Didar.Tests;

public sealed class DidarOrderSourceTests
{
	[Fact]
	public async Task FetchOrdersAsync_pages_with_from_limit_total_count_and_filters_statuses()
	{
		var handler = new RecordingHandler(
		    JsonResponse("""
            {
              "Response": {
                "TotalCount": 3,
                "List": [
                  {
                    "Id": "invoice-1",
                    "Status": "Approved",
                    "CreateDate": "2026-05-28T09:00:00Z",
                    "ModifiedDate": "2026-05-28T10:00:00Z",
                    "customerName": "Customer One",
                    "products": [
                      { "code": "sku-1", "quantity": 2, "price": 100 }
                    ]
                  },
                  {
                    "Id": "invoice-2",
                    "Status": "Draft",
                    "CreateDate": "2026-05-28T11:00:00Z",
                    "ModifiedDate": "2026-05-28T12:00:00Z"
                  }
                ]
              }
            }
            """),
		    JsonResponse("""
            {
              "Response": {
                "TotalCount": 3,
                "List": [
                  {
                    "Id": "invoice-3",
                    "Status": "Approved",
                    "CreateDate": "2026-05-28T13:00:00Z",
                    "ModifiedDate": "2026-05-28T14:00:00Z",
                    "products": [
                      { "code": "sku-3", "quantity": 1, "price": 150 }
                    ]
                  }
                ]
              }
            }
            """));
		var cursorRepository = new InMemoryCursorRepository();
		var source = new DidarOrderSource(
		    new TestHttpClientFactory(new HttpClient(handler) { BaseAddress = new Uri("https://didar.test/") }),
		    cursorRepository,
		    Options.Create(new DidarApiOptions
		    {
			    ApiKey = "secret",
			    MaxPerPage = 2,
			    RateLimitPerMinute = 0,
			    RetryCount = 0,
			    InvoiceSearchEndpoint = "api/invoice/search",
			    ApprovedInvoiceStatuses = ["Approved"]
		    }),
		    NullLogger<DidarOrderSource>.Instance);

		var orders = await source.FetchOrdersAsync(
		    DateTimeOffset.Parse("2026-05-27T00:00:00Z"),
		    statuses: null);

		Assert.Equal(["invoice-1", "invoice-3"], orders.Select(o => o.DidarOrderId).ToArray());
		Assert.Equal(2, handler.Requests.Count);
		Assert.All(handler.Requests, request => Assert.Contains("apikey=secret", request.Uri.Query));
		Assert.Equal([0, 2], handler.Requests.Select(r => r.Body.GetProperty("From").GetInt32()).ToArray());
		Assert.All(handler.Requests, request => Assert.Equal(2, request.Body.GetProperty("Limit").GetInt32()));
		Assert.All(handler.Requests, request =>
		{
			var criteria = request.Body.GetProperty("Criteria");
			Assert.Empty(criteria.EnumerateObject());
			Assert.False(criteria.TryGetProperty("Status", out _));
			Assert.False(criteria.TryGetProperty("Statuses", out _));
		});
		Assert.Null(cursorRepository.Stored);
	}

	[Fact]
	public async Task FetchOrdersAsync_limits_page_size_to_capacity_without_advancing_cursor()
	{
		var handler = new RecordingHandler(
		    JsonResponse("""
            {
              "Response": {
                "TotalCount": 250,
                "List": [
                  {
                    "Id": "invoice-1",
                    "Status": "Approved",
                    "CreateDate": "2026-05-28T09:00:00Z",
                    "ModifiedDate": "2026-05-28T10:00:00Z",
                    "products": [
                      { "code": "sku-1", "quantity": 1, "price": 100 }
                    ]
                  },
                  {
                    "Id": "invoice-2",
                    "Status": "Approved",
                    "CreateDate": "2026-05-28T11:00:00Z",
                    "ModifiedDate": "2026-05-28T12:00:00Z",
                    "products": [
                      { "code": "sku-2", "quantity": 1, "price": 200 }
                    ]
                  }
                ]
              }
            }
            """));
		var cursorRepository = new InMemoryCursorRepository();
		var source = new DidarOrderSource(
		    new TestHttpClientFactory(new HttpClient(handler) { BaseAddress = new Uri("https://didar.test/") }),
		    cursorRepository,
		    Options.Create(new DidarApiOptions
		    {
			    ApiKey = "secret",
			    MaxPerPage = 500,
			    RateLimitPerMinute = 0,
			    RetryCount = 0,
			    InvoiceSearchEndpoint = "api/invoice/search",
			    ApprovedInvoiceStatuses = ["Approved"]
		    }),
		    NullLogger<DidarOrderSource>.Instance);

		var orders = await source.FetchOrdersAsync(
		    changedAfter: null,
		    statuses: null,
		    maxItems: 2);

		Assert.Equal(["invoice-1", "invoice-2"], orders.Select(o => o.DidarOrderId).ToArray());
		var request = Assert.Single(handler.Requests);
		Assert.Equal(2, request.Body.GetProperty("Limit").GetInt32());
		Assert.Equal(0, request.Body.GetProperty("From").GetInt32());
		var criteria = request.Body.GetProperty("Criteria");
		Assert.Empty(criteria.EnumerateObject());
		Assert.False(criteria.TryGetProperty("Status", out _));
		Assert.False(criteria.TryGetProperty("Statuses", out _));
		Assert.Null(cursorRepository.Stored);
	}

	[Fact]
	public async Task FetchOrdersAsync_ParsesPascalCaseCustomerAndNestedProductCode()
	{
		var handler = new RecordingHandler(
		    JsonResponse("""
            {
              "Response": {
                "TotalCount": 1,
                "List": [
                  {
                    "InvoiceId": "invoice-1",
                    "InvoiceStatus": "Approved",
                    "CreateDate": "2026-05-28T09:00:00Z",
                    "ModifiedDate": "2026-05-28T10:00:00Z",
                    "Person": {
                      "Id": "person-1",
                      "Name": "Customer One",
                      "MobilePhone": "09120000000"
                    },
                    "Address": {
                      "Province": "Tehran",
                      "City": "Tehran",
                      "FullAddress": "Address 1",
                      "PostalCode": "1111111111"
                    },
                    "Products": [
                      {
                        "Product": { "Code": "SKU-1", "Name": "Product 1" },
                        "Quantity": 2,
                        "UnitPrice": 100
                      }
                    ]
                  }
                ]
              }
            }
            """));
		var cursorRepository = new InMemoryCursorRepository();
		var source = new DidarOrderSource(
		    new TestHttpClientFactory(new HttpClient(handler) { BaseAddress = new Uri("https://didar.test/") }),
		    cursorRepository,
		    Options.Create(new DidarApiOptions
		    {
			    ApiKey = "secret",
			    MaxPerPage = 10,
			    RateLimitPerMinute = 0,
			    RetryCount = 0,
			    InvoiceSearchEndpoint = "api/invoice/search",
			    ApprovedInvoiceStatuses = ["Approved"]
		    }),
		    NullLogger<DidarOrderSource>.Instance);

		var orders = await source.FetchOrdersAsync(
		    changedAfter: null,
		    statuses: null,
		    maxItems: 10);

		var order = Assert.Single(orders);
		Assert.Equal("invoice-1", order.DidarOrderId);
		Assert.Equal("Customer One", order.Customer.FullName);
		Assert.Equal("09120000000", order.Customer.Mobile);
		Assert.Equal("Tehran", order.BillingAddress?.City);
		var line = Assert.Single(order.Items);
		Assert.Equal("SKU-1", line.Sku);
		Assert.Equal(2, line.Quantity);
		Assert.Equal(100, line.UnitPrice);
	}

	[Fact]
	public async Task FetchOrdersAsync_reads_accounting_invoices_for_deal_search_v2_carriers()
	{
		var handler = new RecordingHandler(
		    JsonResponse("""
            {
              "Response": {
                "TotalCount": 1,
                "List": [
                  {
                    "Id": "deal-1",
                    "Title": "Deal One",
                    "Status": "Won",
                    "RegisterTime": "2026-06-02T16:43:23Z",
                    "PipelineId": "pipeline-1",
                    "PipelineStageId": "stage-1"
                  }
                ]
              }
            }
            """),
		    JsonResponse("""
            {
              "Response": {
                "Invoices": [
                  {
                    "Id": 2191446,
                    "DealId": "deal-1",
                    "InvoiceType": "Invoice",
                    "IsCanceled": false,
                    "IsDeleted": false
                  }
                ],
                "TotalCount": 1
              }
            }
            """),
		    JsonResponse("""
            {
              "InvoiceResponse": {
                "Id": 2191446,
                "DealId": "deal-1",
                "InvoiceType": "Invoice",
                "IsCanceled": false,
                "IsDeleted": false,
                "InvoiceFormattedNumber": "I-1",
                "CreatedOn": "2026-06-02T16:44:22Z",
                "IssueDate": "2026-06-02T16:43:55Z",
                "FinalPrice": 2200000,
                "TotalTaxPrice": 200000,
                "BuyerInfo": {
                  "BuyerName": "دکتر هلین",
                  "BuyerMobilePhone": "",
                  "BuyerEmail": ""
                },
                "Creator": {
                  "DisplayName": " شکری",
                  "MobilePhone": "09159963542",
                  "Email": "mahdi.shookri2020@gmail.com"
                },
                "Items": [
                  {
                    "ProductId": "didar-product-1",
                    "ProductCode": "90159341",
                    "Title": "Synced Product",
                    "Quantity": 2,
                    "UnitPrice": 1000000,
                    "Discount": 0,
                    "TaxPrice": 200000
                  }
                ]
              }
            }
            """));
		var cursorRepository = new InMemoryCursorRepository();
		var source = new DidarOrderSource(
		    new TestHttpClientFactory(new HttpClient(handler) { BaseAddress = new Uri("https://didar.test/") }),
		    cursorRepository,
		    Options.Create(new DidarApiOptions
		    {
			    ApiKey = "secret",
			    MaxPerPage = 10,
			    RateLimitPerMinute = 0,
			    RetryCount = 0,
			    InvoiceSearchEndpoint = "api/deal/search_v2",
			    InvoiceListByDealEndpoint = "api/AccountingInvoice/GetListByDealId",
			    InvoiceGetEndpoint = "api/AccountingInvoice/Get",
			    InvoiceBizDomainId = "biz-1",
			    ApprovedInvoiceStatuses = ["Invoice"]
		    }),
		    NullLogger<DidarOrderSource>.Instance);

		var orders = await source.FetchOrdersAsync(
		    changedAfter: null,
		    statuses: null,
		    maxItems: 10);

		var order = Assert.Single(orders);
		Assert.Equal("2191446", order.DidarOrderId);
		Assert.Equal("deal-1", order.DidarDealId);
		Assert.Equal("2191446", order.DidarInvoiceId);
		Assert.Equal("Invoice", order.Status);
		Assert.Equal("I-1", order.OrderNumber);
		Assert.Equal(2200000, order.TotalAmount);
		Assert.Equal(200000, order.TaxAmount);
		Assert.Equal("دکتر هلین", order.Customer.FullName);
		Assert.Null(order.Customer.Mobile);
		Assert.Equal("didar-deal-1@corevia.local", order.Customer.Email);
		var line = Assert.Single(order.Items);
		Assert.Equal("90159341", line.Sku);
		Assert.Equal(2, line.Quantity);
		Assert.Equal(1000000, line.UnitPrice);
		Assert.Equal(200000, line.TaxAmount);

		Assert.Equal(
		    ["/api/deal/search_v2", "/api/AccountingInvoice/GetListByDealId", "/api/AccountingInvoice/Get"],
		    handler.Requests.Select(r => r.Uri.AbsolutePath).ToArray());
		Assert.Equal("deal-1", handler.Requests[1].Body.GetProperty("DealId").GetString());
		Assert.Equal("biz-1", handler.Requests[1].Body.GetProperty("BizDomainId").GetString());
		Assert.Equal("2191446", handler.Requests[2].Body.GetProperty("id").GetString());
	}

	[Fact]
	public async Task FetchOrdersAsync_retries_with_live_seller_biz_domain_when_configured_biz_domain_returns_no_invoices()
	{
		var handler = new RecordingHandler(
		    JsonResponse("""
	            {
	              "Response": {
	                "TotalCount": 1,
	                "List": [
	                  {
	                    "Id": "deal-1",
	                    "Title": "Deal One",
	                    "Status": "Won",
	                    "RegisterTime": "2026-06-02T16:43:23Z",
	                    "PipelineId": "pipeline-1",
	                    "PipelineStageId": "stage-1"
	                  }
	                ]
	              }
	            }
	            """),
		    JsonResponse("""
	            {
	              "Response": {
	                "Invoices": [],
	                "TotalCount": 0
	              }
	            }
	            """),
		    JsonResponse("""
	            {
	              "Response": {
	                "BizDomainId": "biz-live"
	              }
	            }
	            """),
		    JsonResponse("""
	            {
	              "Response": {
	                "Invoices": [
	                  {
	                    "Id": 2191446,
	                    "DealId": "deal-1",
	                    "InvoiceType": "Invoice",
	                    "IsCanceled": false,
	                    "IsDeleted": false
	                  }
	                ],
	                "TotalCount": 1
	              }
	            }
	            """),
		    JsonResponse("""
	            {
	              "InvoiceResponse": {
	                "Id": 2191446,
	                "DealId": "deal-1",
	                "InvoiceType": "Invoice",
	                "IsCanceled": false,
	                "IsDeleted": false,
	                "InvoiceFormattedNumber": "I-1",
	                "CreatedOn": "2026-06-02T16:44:22Z",
	                "IssueDate": "2026-06-02T16:43:55Z",
	                "FinalPrice": 2200000,
	                "TotalTaxPrice": 200000,
	                "BuyerInfo": {
	                  "BuyerName": "دکتر هلین"
	                },
	                "Items": [
	                  {
	                    "ProductId": "didar-product-1",
	                    "ProductCode": "90159341",
	                    "Title": "Synced Product",
	                    "Quantity": 2,
	                    "UnitPrice": 1000000,
	                    "TaxPrice": 200000
	                  }
	                ]
	              }
	            }
	            """));
		var cursorRepository = new InMemoryCursorRepository();
		var source = new DidarOrderSource(
		    new TestHttpClientFactory(new HttpClient(handler) { BaseAddress = new Uri("https://didar.test/") }),
		    cursorRepository,
		    Options.Create(new DidarApiOptions
		    {
			    ApiKey = "secret",
			    MaxPerPage = 10,
			    RateLimitPerMinute = 0,
			    RetryCount = 0,
			    InvoiceSearchEndpoint = "api/deal/search_v2",
			    InvoiceListByDealEndpoint = "api/AccountingInvoice/GetListByDealId",
			    InvoiceGetEndpoint = "api/AccountingInvoice/Get",
			    InvoiceSellerInfoEndpoint = "api/AccountingInvoice/GetSellerInfo",
			    InvoiceBizDomainId = "biz-stale",
			    ApprovedInvoiceStatuses = ["Invoice"]
		    }),
		    NullLogger<DidarOrderSource>.Instance);

		var orders = await source.FetchOrdersAsync(
		    changedAfter: null,
		    statuses: null,
		    maxItems: 10);

		var order = Assert.Single(orders);
		Assert.Equal("2191446", order.DidarOrderId);
		Assert.Equal(
		    ["/api/deal/search_v2", "/api/AccountingInvoice/GetListByDealId", "/api/AccountingInvoice/GetSellerInfo", "/api/AccountingInvoice/GetListByDealId", "/api/AccountingInvoice/Get"],
		    handler.Requests.Select(r => r.Uri.AbsolutePath).ToArray());
		Assert.Equal("biz-stale", handler.Requests[1].Body.GetProperty("BizDomainId").GetString());
		Assert.Equal("biz-live", handler.Requests[3].Body.GetProperty("BizDomainId").GetString());
	}

	[Fact]
	public async Task FetchOrdersByIdsAsync_gets_distinct_invoices_filters_statuses_and_does_not_advance_cursor()
	{
		var handler = new RecordingHandler(
		    JsonResponse("""
            {
              "Response": {
                "Invoice": {
                  "Id": "invoice-1",
                  "Status": "Approved",
                  "CreateDate": "2026-05-28T09:00:00Z",
                  "ModifiedDate": "2026-05-28T10:00:00Z",
                  "customer": {
                    "Id": "customer-1",
                    "fullName": "Customer One",
                    "mobile": "09120000000"
                  },
                  "address": {
                    "province": "Tehran",
                    "city": "Tehran",
                    "address": "Address 1",
                    "postalCode": "1111111111"
                  },
                  "products": [
                    { "productId": "product-1", "code": "sku-1", "quantity": 2, "price": 100 }
                  ]
                }
              }
            }
            """),
		    new HttpResponseMessage(HttpStatusCode.NotFound),
		    JsonResponse("""
            {
              "Response": {
                "Invoice": {
                  "Id": "invoice-2",
                  "Status": "Draft",
                  "CreateDate": "2026-05-28T11:00:00Z",
                  "ModifiedDate": "2026-05-28T12:00:00Z"
                }
              }
            }
            """));
		var cursorRepository = new InMemoryCursorRepository();
		var source = new DidarOrderSource(
		    new TestHttpClientFactory(new HttpClient(handler) { BaseAddress = new Uri("https://didar.test/") }),
		    cursorRepository,
		    Options.Create(new DidarApiOptions
		    {
			    ApiKey = "secret",
			    RateLimitPerMinute = 0,
			    RetryCount = 0,
			    InvoiceGetEndpoint = "api/invoice/get/{id}",
			    ApprovedInvoiceStatuses = ["Approved"]
		    }),
		    NullLogger<DidarOrderSource>.Instance);

		var orders = await source.FetchOrdersByIdsAsync(["invoice-1", "invoice-1", "missing", "invoice-2"]);

		var order = Assert.Single(orders);
		Assert.Equal("invoice-1", order.DidarOrderId);
		Assert.Equal("Approved", order.Status);
		Assert.Equal("Customer One", order.Customer.FullName);
		Assert.Equal("Tehran", order.BillingAddress?.City);
		Assert.Equal("sku-1", Assert.Single(order.Items).Sku);
		Assert.Null(cursorRepository.Stored);

		Assert.Equal(3, handler.Requests.Count);
		Assert.All(handler.Requests, request =>
		{
			Assert.Equal(HttpMethod.Get, request.Method);
			Assert.Contains("apikey=secret", request.Uri.Query);
		});
		Assert.Equal(
		    ["/api/invoice/get/invoice-1", "/api/invoice/get/missing", "/api/invoice/get/invoice-2"],
		    handler.Requests.Select(r => r.Uri.AbsolutePath).ToArray());
	}

	[Fact]
	public async Task FetchOrdersByIdsAsync_skips_null_invoice_payload_and_incomplete_orders_without_throwing()
	{
		var handler = new RecordingHandler(
		    JsonResponse("""
            {
              "Response": {
                "Invoice": null
              }
            }
            """),
		    JsonResponse("""
            {
              "Response": {
                "Invoice": {
                  "Id": "invoice-no-products",
                  "Status": "Approved",
                  "CreateDate": "2026-05-28T09:00:00Z",
                  "ModifiedDate": "2026-05-28T10:00:00Z"
                }
              }
            }
            """),
		    JsonResponse("""
            {
              "Response": {
                "Invoice": {
                  "Id": "invoice-complete",
                  "Status": "Approved",
                  "CreateDate": "2026-05-28T11:00:00Z",
                  "ModifiedDate": "2026-05-28T12:00:00Z",
                  "products": [
                    { "productId": "product-1", "code": "sku-1", "quantity": 2, "price": 100 }
                  ]
                }
              }
            }
            """));
		var cursorRepository = new InMemoryCursorRepository();
		var source = new DidarOrderSource(
		    new TestHttpClientFactory(new HttpClient(handler) { BaseAddress = new Uri("https://didar.test/") }),
		    cursorRepository,
		    Options.Create(new DidarApiOptions
		    {
			    ApiKey = "secret",
			    RateLimitPerMinute = 0,
			    RetryCount = 0,
			    InvoiceGetEndpoint = "api/invoice/get/{id}",
			    ApprovedInvoiceStatuses = ["Approved"]
		    }),
		    NullLogger<DidarOrderSource>.Instance);

		var orders = await source.FetchOrdersByIdsAsync(["invoice-null", "invoice-no-products", "invoice-complete"]);

		var order = Assert.Single(orders);
		Assert.Equal("invoice-complete", order.DidarOrderId);
		Assert.Equal("sku-1", Assert.Single(order.Items).Sku);
		Assert.Null(cursorRepository.Stored);
	}

	[Fact]
	public async Task FetchOrdersAsync_without_readiness_filter_does_not_fetch_or_advance_cursor()
	{
		var handler = new RecordingHandler();
		var cursorRepository = new InMemoryCursorRepository();
		var source = new DidarOrderSource(
		    new TestHttpClientFactory(new HttpClient(handler) { BaseAddress = new Uri("https://didar.test/") }),
		    cursorRepository,
		    Options.Create(new DidarApiOptions
		    {
			    ApiKey = "secret",
			    RateLimitPerMinute = 0,
			    RetryCount = 0,
			    ApprovedInvoiceStatuses = [],
			    AllowAllOrderStatuses = false
		    }),
		    NullLogger<DidarOrderSource>.Instance);

		var orders = await source.FetchOrdersAsync(
		    changedAfter: null,
		    statuses: null,
		    maxItems: 100);

		Assert.Empty(orders);
		Assert.Empty(handler.Requests);
		Assert.Null(cursorRepository.Stored);
	}

	[Fact]
	public async Task FetchOrdersAsync_with_explicit_allow_all_fetches_all_statuses()
	{
		var handler = new RecordingHandler(
		    JsonResponse("""
            {
              "Response": {
                "TotalCount": 1,
                "List": [
                  {
                    "Id": "invoice-1",
                    "Status": "Draft",
                    "CreateDate": "2026-05-28T09:00:00Z",
                    "ModifiedDate": "2026-05-28T10:00:00Z",
                    "products": [
                      { "code": "sku-1", "quantity": 1, "price": 100 }
                    ]
                  }
                ]
              }
            }
            """));
		var cursorRepository = new InMemoryCursorRepository();
		var source = new DidarOrderSource(
		    new TestHttpClientFactory(new HttpClient(handler) { BaseAddress = new Uri("https://didar.test/") }),
		    cursorRepository,
		    Options.Create(new DidarApiOptions
		    {
			    ApiKey = "secret",
			    MaxPerPage = 10,
			    RateLimitPerMinute = 0,
			    RetryCount = 0,
			    ApprovedInvoiceStatuses = [],
			    AllowAllOrderStatuses = true
		    }),
		    NullLogger<DidarOrderSource>.Instance);

		var orders = await source.FetchOrdersAsync(
		    changedAfter: null,
		    statuses: null,
		    maxItems: 10);

		var order = Assert.Single(orders);
		Assert.Equal("invoice-1", order.DidarOrderId);
		Assert.Single(handler.Requests);
		Assert.Null(cursorRepository.Stored);
	}

	[Fact]
	public async Task FetchOrdersAsync_filters_out_incomplete_orders_without_products()
	{
		var handler = new RecordingHandler(
		    JsonResponse("""
            {
              "Response": {
                "TotalCount": 2,
                "List": [
                  {
                    "Id": "invoice-no-products",
                    "Status": "Approved",
                    "CreateDate": "2026-05-28T09:00:00Z",
                    "ModifiedDate": "2026-05-28T10:00:00Z"
                  },
                  {
                    "Id": "invoice-complete",
                    "Status": "Approved",
                    "CreateDate": "2026-05-28T11:00:00Z",
                    "ModifiedDate": "2026-05-28T12:00:00Z",
                    "products": [
                      { "code": "sku-1", "quantity": 1, "price": 100 }
                    ]
                  }
                ]
              }
            }
            """));
		var cursorRepository = new InMemoryCursorRepository();
		var source = new DidarOrderSource(
		    new TestHttpClientFactory(new HttpClient(handler) { BaseAddress = new Uri("https://didar.test/") }),
		    cursorRepository,
		    Options.Create(new DidarApiOptions
		    {
			    ApiKey = "secret",
			    MaxPerPage = 10,
			    RateLimitPerMinute = 0,
			    RetryCount = 0,
			    InvoiceSearchEndpoint = "api/invoice/search",
			    ApprovedInvoiceStatuses = ["Approved"]
		    }),
		    NullLogger<DidarOrderSource>.Instance);

		var orders = await source.FetchOrdersAsync(
		    changedAfter: null,
		    statuses: null,
		    maxItems: 10);

		var order = Assert.Single(orders);
		Assert.Equal("invoice-complete", order.DidarOrderId);
		Assert.Equal("sku-1", Assert.Single(order.Items).Sku);
	}

	[Fact]
	public async Task AdvanceProcessedCursorAsync_advances_to_latest_processed_order_timestamp()
	{
		var cursorRepository = new InMemoryCursorRepository();
		var source = new DidarOrderSource(
		    new TestHttpClientFactory(new HttpClient(new RecordingHandler()) { BaseAddress = new Uri("https://didar.test/") }),
		    cursorRepository,
		    Options.Create(new DidarApiOptions
		    {
			    ApiKey = "secret",
			    RateLimitPerMinute = 0,
			    RetryCount = 0,
			    ApprovedInvoiceStatuses = ["Approved"]
		    }),
		    NullLogger<DidarOrderSource>.Instance);

		await source.AdvanceProcessedCursorAsync(
		    [
		        new DidarOrderSyncInput
	      {
		DidarOrderId = "invoice-1",
		Status = "Approved",
		CreatedAt = DateTimeOffset.Parse("2026-05-28T09:00:00Z"),
		UpdatedAt = DateTimeOffset.Parse("2026-05-28T10:00:00Z")
	      },
	      new DidarOrderSyncInput
	      {
		DidarOrderId = "invoice-2",
		Status = "Approved",
		CreatedAt = DateTimeOffset.Parse("2026-05-28T11:00:00Z"),
		UpdatedAt = DateTimeOffset.Parse("2026-05-28T12:00:00Z")
	      }
		    ],
		    CancellationToken.None);

		Assert.Equal(
		    DateTimeOffset.Parse("2026-05-28T12:00:00Z"),
		    cursorRepository.Stored?.DateTimeValue);
	}

	private static HttpResponseMessage JsonResponse(string json)
	{
		return new HttpResponseMessage(HttpStatusCode.OK)
		{
			Content = new StringContent(json, Encoding.UTF8, "application/json")
		};
	}

	private sealed class TestHttpClientFactory(HttpClient client) : IHttpClientFactory
	{
		public HttpClient CreateClient(string name) => client;
	}

	private sealed class RecordingHandler(params HttpResponseMessage[] responses) : HttpMessageHandler
	{
		private readonly Queue<HttpResponseMessage> _responses = new(responses);

		public List<RecordedRequest> Requests { get; } = [];

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			var content = request.Content is null
			    ? "{}"
			    : await request.Content.ReadAsStringAsync(cancellationToken);

			Requests.Add(new RecordedRequest(
			    request.Method,
			    request.RequestUri ?? new Uri("/", UriKind.Relative),
			    JsonDocument.Parse(content).RootElement.Clone()));

			return _responses.Dequeue();
		}
	}

	private sealed record RecordedRequest(HttpMethod Method, Uri Uri, JsonElement Body);

	private sealed class InMemoryCursorRepository : ISyncCursorRepository
	{
		public SyncCursor? Stored { get; private set; }

		public Task<SyncCursor?> GetAsync(string name, CancellationToken cancellationToken = default)
		{
			return Task.FromResult(Stored);
		}

		public Task<SyncCursor> UpsertAsync(SyncCursor cursor, CancellationToken cancellationToken = default)
		{
			Stored = cursor;
			return Task.FromResult(cursor);
		}
	}
}
