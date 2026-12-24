using System.Net;
using BusinessIdExtension.Core;
using Corevia.Kit.CT.Abstractions;
using ErrorHandling.Core.Exceptions;
using EventBus.Abstractions;
using InvoiceService.Api.Contracts.PosPayments;
using InvoiceService.Api.Controllers;
using InvoiceService.Contracts.Events;
using InvoiceService.Domain.Clients;
using InvoiceService.Domain.Accounting;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using InvoiceService.Infrastructure.CT;
using InvoiceService.Infrastructure.Events;
using InvoiceService.Infrastructure.ServiceClients;
using InvoiceService.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;
using Xunit;

namespace InvoiceService.Infrastructure.Tests;

public sealed class InvoiceApprovalBusinessFlowTests
{
	[Fact]
	public void SepidarDbProvider_keeps_real_accounting_workflow_registration()
	{
		var configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(new Dictionary<string, string?>
			{
				["ServiceProvider:DefaultProvider"] = "SepidarDB",
				["SQLSERVER_HOST"] = "localhost",
				["SQLSERVER_PORT"] = "1433",
				["SQLSERVER_DB"] = "SepidarDB"
			})
			.Build();
		var services = new ServiceCollection();

		services.AddInvoiceInfrastructure(configuration);

		var registrations = services
			.Where(descriptor => descriptor.ServiceType == typeof(IInvoiceAccountingWorkflow))
			.ToArray();

		Assert.Single(registrations);
		Assert.NotNull(registrations[0].ImplementationFactory);
	}

	[Fact]
	public void SepidarRestProvider_does_not_register_change_tracking()
	{
		var configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(new Dictionary<string, string?>
			{
				["ServiceProvider:DefaultProvider"] = "SepidarRest"
			})
			.Build();
		var services = new ServiceCollection();

		services.AddInvoiceInfrastructure(configuration);

		Assert.DoesNotContain(
			services,
			descriptor => descriptor.ServiceType == typeof(IChangeTrackingChangeHandler));
		Assert.DoesNotContain(
			services,
			descriptor => descriptor.ServiceType == typeof(IHostedService) &&
				descriptor.ImplementationType?.Name == "ChangeTrackingPollingService");
	}

	[Fact]
	public async Task ApprovedInvoiceFlow_starts_pos_payment_and_creates_approved_payment_notice_only_after_webhook_confirmation()
	{
		var invoiceId = SepidarBusinessId.Invoice(1001);
		var receiptId = SepidarBusinessId.Receipt(7001);
		var customerId = SepidarBusinessId.Customer(501);
		var approvedAt = new DateTime(2026, 6, 21, 11, 30, 0);
		var options = Options.Create(new InvoiceApprovalOptions
		{
			ApprovedStateRefs = [2],
			CreateReceiptOnApproval = true,
			CreateApprovedReceiptOnApproval = true,
			ReceiptApprovedStateRef = 2,
			ReceiptDefaultStateRef = 1,
			ReceiptBankAccountRef = 900,
			ReceiptPosRef = 900,
			ReceiptDescriptionTemplate = "بابت فاکتور به شماره {Number}"
		});

		var invoices = new FakeInvoiceRepository(new Invoice
		{
			Id = invoiceId,
			Number = 12345,
			Date = approvedAt.Date,
			CustomerId = customerId,
			NetPrice = 125000
		});
		var receipts = new FakeReceiptRepository(receiptId);
		var pos = new FakePosServiceClient(new PosInvoicePaymentStartResult(true, "pos-request-1", null));
		var accounting = new FakePaymentNoticeAccountingRepository(initialCustomerRemaining: 500000m);
		var eventBus = new DispatchingEventBus();
		var approvedReceiptService = new ApprovedInvoiceReceiptService(
			invoices,
			receipts,
			new NoopInvoiceAccountingWorkflow(),
			options,
			Options.Create(new InvoiceAccountingOptions()),
			NullLogger<ApprovedInvoiceReceiptService>.Instance);
		var invoiceReceiptHandler = new InvoiceApprovedReceiptHandler(
			invoices,
			new NoopInvoiceAccountingWorkflow(),
			new Lazy<IPosServiceClient>(() => pos),
			new Lazy<IApprovedInvoiceReceiptService>(() => approvedReceiptService),
			options,
			Options.Create(new InvoiceAccountingOptions()),
			NullLogger<InvoiceApprovedReceiptHandler>.Instance);
		var paymentAccountingHandler = new PaymentNoticeApprovedAccountingHandler(
			accounting,
			NullLogger<PaymentNoticeApprovedAccountingHandler>.Instance);
		var invoiceCtHandler = new InvoiceApprovalCTHandler(
			eventBus,
			options,
			NullLogger<InvoiceApprovalCTHandler>.Instance);
		var paymentNoticeCtHandler = new PaymentNoticeApprovalCTHandler(
			eventBus,
			options,
			NullLogger<PaymentNoticeApprovalCTHandler>.Instance);

		eventBus.WhenPublished<InvoiceApprovedIntegrationEvent>(invoiceReceiptHandler.HandleAsync);
		eventBus.WhenPublished<PaymentNoticeApprovedIntegrationEvent>(paymentAccountingHandler.HandleAsync);

		var approvedInvoiceChanges = new[]
		{
			BuildInvoiceChange(ChangeTrackingOperation.Update, 1001, stateRef: 2, netPrice: 125000m, approvedAt)
		};
		var invoiceEventsPublished = await invoiceCtHandler.HandleChangesAsync(approvedInvoiceChanges);

		Assert.Equal(1, invoiceEventsPublished);
		Assert.Single(eventBus.Published.OfType<InvoiceApprovedIntegrationEvent>());
		Assert.Equal(1, pos.CallCount);
		Assert.NotNull(pos.LastRequest);
		Assert.Equal(invoiceId, pos.LastRequest!.InvoiceId);
		Assert.Equal($"pos-{invoiceId}", pos.LastRequest.RequestId);
		Assert.Equal(125000m, pos.LastRequest.Amount);
		Assert.Equal(0, receipts.CreateCallCount);
		Assert.Null(receipts.CreatedReceipt);

		var createdReceiptId = await approvedReceiptService.CreateApprovedReceiptAsync(
			invoiceId,
			"pos-request-1",
			"txn-1",
			12345,
			approvedAt,
			125000m);

		Assert.Equal(receiptId, createdReceiptId);
		Assert.Equal(1, receipts.CreateCallCount);
		Assert.NotNull(receipts.CreatedReceipt);
		Assert.Equal(invoiceId, receipts.CreatedReceipt!.InvoiceId);
		Assert.StartsWith("corevia-pos-receipt-", receipts.CreatedReceipt.IdempotencyKey);
		Assert.True(receipts.CreatedReceipt.IssueApprovedOnCreate);
		Assert.Equal(2, receipts.CreatedReceipt.ReceiptStateRef);
		Assert.Equal(900, receipts.CreatedReceipt.PosRef);
		Assert.Empty(receipts.CreatedReceipt.Drafts);
		Assert.Equal("بابت فاکتور به شماره 12345", receipts.CreatedReceipt.Description);
		Assert.Equal(approvedAt.Date, receipts.CreatedReceipt.Date);
		Assert.False(receipts.CreatedReceipt.SettleInvoiceRemainder);

		var approvedPaymentNoticeChanges = new[]
		{
			BuildReceiptChange(
				ChangeTrackingOperation.Insert,
				7001,
				state: 2,
				totalAmount: 125000m,
				receiptAmount: 125000m,
				approvedAt,
				receiptGuid: "corevia-invoice-receipt-1001")
		};
		var paymentNoticeEventsPublished = await paymentNoticeCtHandler.HandleChangesAsync(approvedPaymentNoticeChanges);
		var paymentNoticeEventsPublishedOnReplay = await paymentNoticeCtHandler.HandleChangesAsync(approvedPaymentNoticeChanges);

		Assert.Equal(1, paymentNoticeEventsPublished);
		Assert.Equal(1, paymentNoticeEventsPublishedOnReplay);
		Assert.Equal(2, eventBus.Published.OfType<PaymentNoticeApprovedIntegrationEvent>().Count());
		Assert.Equal(2, accounting.ApplyCallCount);
		Assert.Equal(375000m, accounting.CustomerRemaining);
		Assert.Equal(125000m, accounting.LastAppliedAmount);
		Assert.Equal(receiptId, accounting.LastRequest?.ReceiptId);
		Assert.Equal(invoiceId, accounting.LastRequest?.InvoiceId);
	}

	[Fact]
	public async Task Registered_invoice_insert_publishes_approval_event_when_state_is_configured_as_approved()
	{
		var eventBus = new DispatchingEventBus();
		var handler = new InvoiceApprovalCTHandler(
			eventBus,
			Options.Create(new InvoiceApprovalOptions { ApprovedStateRefs = [1] }),
			NullLogger<InvoiceApprovalCTHandler>.Instance);

		var processed = await handler.HandleChangesAsync(
		[
			BuildInvoiceChange(ChangeTrackingOperation.Insert, 7858, stateRef: 1, netPrice: 350000m, DateTime.UtcNow)
		]);

		Assert.Equal(1, processed);
		var published = Assert.Single(eventBus.Published.OfType<InvoiceApprovedIntegrationEvent>());
		Assert.Equal(SepidarBusinessId.Invoice(7858), published.InvoiceId);
		Assert.Equal(1, published.ApprovedStatusCode);
	}

	[Fact]
	public async Task Approved_receipt_requests_invoice_remainder_settlement_when_customer_option_is_enabled()
	{
		var invoiceId = SepidarBusinessId.Invoice(1010);
		var receiptId = SepidarBusinessId.Receipt(7010);
		var customerId = SepidarBusinessId.Customer(510);
		var options = Options.Create(new InvoiceApprovalOptions
		{
			SettleInvoiceRemainderAfterReceipt = true,
			ReceiptApprovedStateRef = 2,
			ReceiptPosRef = 900
		});
		var invoices = new FakeInvoiceRepository(new Invoice
		{
			Id = invoiceId,
			Number = 45678,
			Date = new DateTime(2026, 10, 8),
			CustomerId = customerId,
			NetPrice = 250000
		});
		var receipts = new FakeReceiptRepository(receiptId);
		var service = new ApprovedInvoiceReceiptService(
			invoices,
			receipts,
			new NoopInvoiceAccountingWorkflow(),
			options,
			Options.Create(new InvoiceAccountingOptions()),
			NullLogger<ApprovedInvoiceReceiptService>.Instance);

		await service.CreateApprovedReceiptAsync(
			invoiceId,
			"pos-request-2",
			"txn-2",
			45678,
			new DateTime(2026, 10, 8),
			250000m);

		Assert.NotNull(receipts.CreatedReceipt);
		Assert.True(receipts.CreatedReceipt!.SettleInvoiceRemainder);
	}

	[Fact]
	public async Task PosStart_retries_transport_failures_three_times_then_terminalizes_request()
	{
		var handler = new CountingPosStartHandler(throwTransportFailure: true);
		var store = new InMemoryPendingPosPaymentStore();
		var configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(new Dictionary<string, string?>
			{
				["INVOICE_BASE_URL"] = "http://invoice-service"
			})
			.Build();
		var client = new PosServiceClient(
			new HttpClient(handler) { BaseAddress = new Uri("http://pos-service/") },
			configuration,
			store,
			Options.Create(new ServiceClientsOptions
			{
				PosStartPaymentPath = "/v1/api/pos/purchase/callback"
			}),
			Options.Create(new PosPaymentCallbackOptions
			{
				StartRetryCount = 3,
				StartRetryDelaySeconds = 0
			}),
			NullLogger<PosServiceClient>.Instance);
		var request = new PosInvoicePaymentRequest(
			"pos-1001",
			SepidarBusinessId.Invoice(1001),
			12345,
			SepidarBusinessId.Customer(501),
			125000m,
			"test",
			DateTime.UtcNow,
			"sep-main");

		await Assert.ThrowsAsync<ExternalServiceException>(() =>
			client.StartInvoicePaymentAsync(request));

		Assert.Equal(3, handler.CallCount);
		Assert.Contains("pos-1001", handler.LastBody);
		var terminal = await store.GetByRequestIdAsync(request.RequestId);
		Assert.NotNull(terminal);
		Assert.True(terminal!.Completed);

		var replay = await client.StartInvoicePaymentAsync(request);

		Assert.True(replay.Accepted);
		Assert.Equal(3, handler.CallCount);
	}

	[Fact]
	public async Task PosWebhookConfirmation_is_idempotent_for_same_request_transaction_and_invoice()
	{
		var invoiceId = SepidarBusinessId.Invoice(1001);
		var receiptId = SepidarBusinessId.Receipt(7001);
		var approvedAt = new DateTime(2026, 6, 21, 11, 30, 0);
		var options = Options.Create(new InvoiceApprovalOptions
		{
			ApprovedStateRefs = [2],
			CreateReceiptOnApproval = true,
			CreateApprovedReceiptOnApproval = true,
			ReceiptApprovedStateRef = 2,
			ReceiptDefaultStateRef = 1,
			ReceiptBankAccountRef = 900,
			ReceiptPosRef = 900,
			ReceiptDescriptionTemplate = "Auto receipt for approved invoice {Number}"
		});
		var invoices = new FakeInvoiceRepository(new Invoice
		{
			Id = invoiceId,
			Number = 12345,
			Date = approvedAt.Date,
			CustomerId = SepidarBusinessId.Customer(501),
			NetPrice = 125000
		});
		var receipts = new FakeReceiptRepository(receiptId);
		var service = new ApprovedInvoiceReceiptService(
			invoices,
			receipts,
			new NoopInvoiceAccountingWorkflow(),
			options,
			Options.Create(new InvoiceAccountingOptions()),
			NullLogger<ApprovedInvoiceReceiptService>.Instance);

		var first = await service.CreateApprovedReceiptAsync(
			invoiceId,
			"pos-request-1",
			"txn-1",
			12345,
			approvedAt,
			125000m);
		var second = await service.CreateApprovedReceiptAsync(
			invoiceId,
			"pos-request-1",
			"txn-1",
			12345,
			approvedAt,
			125000m);

		Assert.Equal(first, second);
		Assert.Equal(1, receipts.CreateCallCount);
	}

	[Fact]
	public async Task PosWebhookConfirmation_rejects_paid_amount_mismatch()
	{
		var invoiceId = SepidarBusinessId.Invoice(1001);
		var approvedAt = new DateTime(2026, 6, 21, 11, 30, 0);
		var options = Options.Create(new InvoiceApprovalOptions
		{
			ApprovedStateRefs = [2],
			CreateReceiptOnApproval = true,
			CreateApprovedReceiptOnApproval = true,
			ReceiptApprovedStateRef = 2,
			ReceiptDefaultStateRef = 1,
			ReceiptBankAccountRef = 900,
			ReceiptPosRef = 900,
			ReceiptDescriptionTemplate = "Auto receipt for approved invoice {Number}"
		});
		var invoices = new FakeInvoiceRepository(new Invoice
		{
			Id = invoiceId,
			Number = 12345,
			Date = approvedAt.Date,
			CustomerId = SepidarBusinessId.Customer(501),
			NetPrice = 125000
		});
		var receipts = new FakeReceiptRepository(SepidarBusinessId.Receipt(7001));
		var service = new ApprovedInvoiceReceiptService(
			invoices,
			receipts,
			new NoopInvoiceAccountingWorkflow(),
			options,
			Options.Create(new InvoiceAccountingOptions()),
			NullLogger<ApprovedInvoiceReceiptService>.Instance);

		var exception = await Assert.ThrowsAsync<BadRequestException>(() =>
			service.CreateApprovedReceiptAsync(
				invoiceId,
				"pos-request-1",
				"txn-1",
				12345,
				approvedAt,
				120000m));

		Assert.Equal("PosPaidAmountMismatch", exception.ErrorCode);
		Assert.Equal(0, receipts.CreateCallCount);
	}

	[Theory]
	[InlineData("00")]
	[InlineData("100")]
	public async Task PosCallbackAdapter_creates_receipt_for_a_successful_provider_result_and_marks_pending_payment_completed(
		string responseCode)
	{
		var invoiceId = SepidarBusinessId.Invoice(1001);
		var pending = new PendingPosInvoicePayment(
			"callback-token",
			"request-1",
			invoiceId,
			12345,
			125000m,
			DateTime.UtcNow);
		var store = new FakePendingPosPaymentStore(pending);
		var receiptService = new FakeApprovedInvoiceReceiptService(SepidarBusinessId.Receipt(7001));
		var controller = new PosPaymentWebhookController(
			receiptService,
			store,
			Options.Create(new PosPaymentCallbackOptions()),
			new TestHostEnvironment(Environments.Production),
			NullLogger<PosPaymentWebhookController>.Instance);

		var result = await controller.Callback(
			"callback-token",
			new PosPurchaseCallbackResult
			{
				IsSuccessful = true,
				ResponseCode = responseCode,
				RetrievalReferenceNumber = "rrn-1",
				TraceNumber = "trace-1",
				ApprovedAmount = "125000"
			},
			CancellationToken.None);

		var objectResult = Assert.IsType<ObjectResult>(result);
		Assert.Equal(StatusCodes.Status201Created, objectResult.StatusCode);
		Assert.Equal(1, receiptService.CreateCallCount);
		Assert.Equal(invoiceId, receiptService.LastInvoiceId);
		Assert.Equal("request-1", receiptService.LastRequestId);
		Assert.Equal("rrn-1", receiptService.LastTransactionReference);
		Assert.True(store.LastCompleted?.Completed);
	}

	[Fact]
	public async Task PosCallbackAdapter_treats_cancelled_pos_as_paid_in_development()
	{
		var invoiceId = SepidarBusinessId.Invoice(1001);
		var pending = new PendingPosInvoicePayment(
			"callback-token",
			"request-1",
			invoiceId,
			12345,
			125000m,
			DateTime.UtcNow);
		var store = new FakePendingPosPaymentStore(pending);
		var receiptService = new FakeApprovedInvoiceReceiptService(SepidarBusinessId.Receipt(7001));
		var controller = new PosPaymentWebhookController(
			receiptService,
			store,
			Options.Create(new PosPaymentCallbackOptions()),
			new TestHostEnvironment(Environments.Development),
			NullLogger<PosPaymentWebhookController>.Instance);

		var result = await controller.Callback(
			"callback-token",
			new PosPurchaseCallbackResult
			{
				IsSuccessful = false,
				ResponseCode = "CANCELLED"
			},
			CancellationToken.None);

		var objectResult = Assert.IsType<ObjectResult>(result);
		Assert.Equal(StatusCodes.Status201Created, objectResult.StatusCode);
		Assert.Equal(1, receiptService.CreateCallCount);
		Assert.Equal(invoiceId, receiptService.LastInvoiceId);
		Assert.Equal("request-1", receiptService.LastRequestId);
		Assert.Equal("test-pos-request-1", receiptService.LastTransactionReference);
		Assert.True(store.LastCompleted?.Completed);
	}

	[Fact]
	public async Task PosCallbackAdapter_ignores_duplicate_completed_callback()
	{
		var pending = new PendingPosInvoicePayment(
			"callback-token",
			"request-1",
			SepidarBusinessId.Invoice(1001),
			12345,
			125000m,
			DateTime.UtcNow,
			Completed: true);
		var store = new FakePendingPosPaymentStore(pending);
		var receiptService = new FakeApprovedInvoiceReceiptService(SepidarBusinessId.Receipt(7001));
		var controller = new PosPaymentWebhookController(
			receiptService,
			store,
			Options.Create(new PosPaymentCallbackOptions()),
			new TestHostEnvironment(Environments.Production),
			NullLogger<PosPaymentWebhookController>.Instance);

		var result = await controller.Callback(
			"callback-token",
			new PosPurchaseCallbackResult
			{
				IsSuccessful = true,
				ResponseCode = "00",
				RetrievalReferenceNumber = "rrn-1",
				ApprovedAmount = "125000"
			},
			CancellationToken.None);

		Assert.IsType<AcceptedResult>(result);
		Assert.Equal(0, receiptService.CreateCallCount);
	}

	[Fact]
	public async Task PosCallbackAdapter_rejects_amount_mismatch()
	{
		var pending = new PendingPosInvoicePayment(
			"callback-token",
			"request-1",
			SepidarBusinessId.Invoice(1001),
			12345,
			125000m,
			DateTime.UtcNow);
		var store = new FakePendingPosPaymentStore(pending);
		var receiptService = new FakeApprovedInvoiceReceiptService(SepidarBusinessId.Receipt(7001));
		var controller = new PosPaymentWebhookController(
			receiptService,
			store,
			Options.Create(new PosPaymentCallbackOptions()),
			new TestHostEnvironment(Environments.Production),
			NullLogger<PosPaymentWebhookController>.Instance);

		var exception = await Assert.ThrowsAsync<BadRequestException>(() =>
			controller.Callback(
				"callback-token",
				new PosPurchaseCallbackResult
				{
					IsSuccessful = true,
					ResponseCode = "00",
					RetrievalReferenceNumber = "rrn-1",
					ApprovedAmount = "120000"
				},
				CancellationToken.None));

		Assert.Equal("PosPaidAmountMismatch", exception.ErrorCode);
		Assert.Equal(0, receiptService.CreateCallCount);
		Assert.Null(store.LastCompleted);
	}

	[Fact]
	public async Task ApprovedInvoiceFlow_does_not_create_receipt_before_pos_webhook_confirmation()
	{
		var invoiceId = SepidarBusinessId.Invoice(1001);
		var approvedAt = new DateTime(2026, 6, 21, 11, 30, 0);
		var options = Options.Create(new InvoiceApprovalOptions
		{
			ApprovedStateRefs = [2],
			CreateReceiptOnApproval = true,
			CreateApprovedReceiptOnApproval = true,
			ReceiptApprovedStateRef = 2,
			ReceiptDefaultStateRef = 1,
			ReceiptBankAccountRef = 900,
			ReceiptPosRef = 900,
			ReceiptDescriptionTemplate = "Auto receipt for approved invoice {Number}"
		});

		var invoices = new FakeInvoiceRepository(new Invoice
		{
			Id = invoiceId,
			Number = 12345,
			Date = approvedAt.Date,
			CustomerId = SepidarBusinessId.Customer(501),
			NetPrice = 125000
		});
		var receipts = new FakeReceiptRepository(SepidarBusinessId.Receipt(7001));
		var pos = new FakePosServiceClient(new PosInvoicePaymentStartResult(true, "pos-request-2", null));
		var handler = new InvoiceApprovedReceiptHandler(
			invoices,
			new NoopInvoiceAccountingWorkflow(),
			new Lazy<IPosServiceClient>(() => pos),
			new Lazy<IApprovedInvoiceReceiptService>(() => new FakeApprovedInvoiceReceiptService(SepidarBusinessId.Receipt(7001))),
			options,
			Options.Create(new InvoiceAccountingOptions()),
			NullLogger<InvoiceApprovedReceiptHandler>.Instance);

		await handler.HandleAsync(new InvoiceApprovedIntegrationEvent
		{
			InvoiceId = invoiceId,
			Number = 12345,
			Date = approvedAt,
			Description = "POS_ONLY",
			CustomerId = SepidarBusinessId.Customer(501),
			ApprovedStatusCode = 2,
			PreviousStatusCode = 1,
			NetPrice = 125000m
		});

		Assert.Equal(1, pos.CallCount);
		Assert.Equal(0, receipts.CreateCallCount);
		Assert.Null(receipts.CreatedReceipt);
	}

	[Theory]
	[InlineData(null, 0)]
	[InlineData("customer note without a flow key", 0)]
	[InlineData("RECEIPT_ONLY", 0)]
	[InlineData("POS_ONLY", 1)]
	[InlineData("POS_AND_PAYMENT_GATEWAY", 1)]
	public async Task ApprovedInvoiceFlow_requires_a_configured_description_key(string? description, int expectedPosCalls)
	{
		var invoiceId = SepidarBusinessId.Invoice(1001);
		var approvedAt = new DateTime(2026, 6, 21, 11, 30, 0);
		var options = Options.Create(new InvoiceApprovalOptions
		{
			CreateReceiptOnApproval = true,
			PosAndPaymentGatewayKey = "POS_AND_PAYMENT_GATEWAY",
			PosOnlyKey = "POS_ONLY",
			ReceiptOnlyKey = "RECEIPT_ONLY"
		});
		var invoices = new FakeInvoiceRepository(new Invoice
		{
			Id = invoiceId,
			Number = 12345,
			Date = approvedAt.Date,
			CustomerId = SepidarBusinessId.Customer(501),
			NetPrice = 125000
		});
		var pos = new FakePosServiceClient(new PosInvoicePaymentStartResult(true, "pos-request-1", null));
		var approvedReceipt = new FakeApprovedInvoiceReceiptService(SepidarBusinessId.Receipt(7001));
		var handler = new InvoiceApprovedReceiptHandler(
			invoices,
			new NoopInvoiceAccountingWorkflow(),
			new Lazy<IPosServiceClient>(() => pos),
			new Lazy<IApprovedInvoiceReceiptService>(() => approvedReceipt),
			options,
			Options.Create(new InvoiceAccountingOptions()),
			NullLogger<InvoiceApprovedReceiptHandler>.Instance);

		await handler.HandleAsync(new InvoiceApprovedIntegrationEvent
		{
			InvoiceId = invoiceId,
			Number = 12345,
			Date = approvedAt,
			Description = description,
			ApprovedStatusCode = 2,
			PreviousStatusCode = 1,
			NetPrice = 125000m
		});

		Assert.Equal(expectedPosCalls, pos.CallCount);
		Assert.Equal(description?.Equals("RECEIPT_ONLY", StringComparison.Ordinal) == true ? 1 : 0, approvedReceipt.CreateCallCount);
	}

	[Fact]
	public async Task ApprovedInvoiceFlow_uses_default_pos_device_when_description_has_no_selector()
	{
		var pos = await RunPosSelectionFlowAsync(
			"POS_ONLY",
			new InvoicePosDeviceOptions { Code = "sep-main", Type = "Sep" },
			new InvoicePosDeviceOptions { Code = "bpm-main", Type = "BehPardakhtMellat" });

		Assert.Equal("sep-main", pos.LastRequest?.PosDeviceCode);
	}

	[Fact]
	public async Task ApprovedInvoiceFlow_selects_pos_device_by_type_from_description()
	{
		var pos = await RunPosSelectionFlowAsync(
			"POS_ONLY POS_TYPE:BehPardakhtMellat",
			new InvoicePosDeviceOptions { Code = "sep-main", Type = "Sep" },
			new InvoicePosDeviceOptions { Code = "bpm-main", Type = "BehPardakhtMellat" });

		Assert.Equal("bpm-main", pos.LastRequest?.PosDeviceCode);
	}

	[Fact]
	public async Task ApprovedInvoiceFlow_selects_pos_device_by_code_from_description()
	{
		var pos = await RunPosSelectionFlowAsync(
			"POS_ONLY POS_DEVICE:bpm-main",
			new InvoicePosDeviceOptions { Code = "sep-main", Type = "Sep" },
			new InvoicePosDeviceOptions { Code = "bpm-main", Type = "BehPardakhtMellat" });

		Assert.Equal("bpm-main", pos.LastRequest?.PosDeviceCode);
	}

	private static async Task<FakePosServiceClient> RunPosSelectionFlowAsync(
		string description,
		params InvoicePosDeviceOptions[] devices)
	{
		var invoiceId = SepidarBusinessId.Invoice(1001);
		var approvedAt = new DateTime(2026, 6, 21, 11, 30, 0);
		var options = Options.Create(new InvoiceApprovalOptions
		{
			CreateReceiptOnApproval = true,
			DefaultPosDeviceCode = "sep-main",
			PosDevices = devices.ToList()
		});
		var invoices = new FakeInvoiceRepository(new Invoice
		{
			Id = invoiceId,
			Number = 12345,
			Date = approvedAt.Date,
			CustomerId = SepidarBusinessId.Customer(501),
			NetPrice = 125000
		});
		var pos = new FakePosServiceClient(new PosInvoicePaymentStartResult(true, "pos-request-1", null));
		var handler = new InvoiceApprovedReceiptHandler(
			invoices,
			new NoopInvoiceAccountingWorkflow(),
			new Lazy<IPosServiceClient>(() => pos),
			new Lazy<IApprovedInvoiceReceiptService>(() => new FakeApprovedInvoiceReceiptService(SepidarBusinessId.Receipt(7001))),
			options,
			Options.Create(new InvoiceAccountingOptions()),
			NullLogger<InvoiceApprovedReceiptHandler>.Instance);

		await handler.HandleAsync(new InvoiceApprovedIntegrationEvent
		{
			InvoiceId = invoiceId,
			Number = 12345,
			Date = approvedAt,
			Description = description,
			ApprovedStatusCode = 2,
			PreviousStatusCode = 1,
			NetPrice = 125000m
		});

		return pos;
	}

	[Fact]
	public async Task DraftPaymentNotice_does_not_publish_approved_event_until_state_changes_to_approved()
	{
		var options = Options.Create(new InvoiceApprovalOptions
		{
			ReceiptApprovedStateRef = 2,
			ReceiptDefaultStateRef = 1
		});
		var eventBus = new DispatchingEventBus();
		var handler = new PaymentNoticeApprovalCTHandler(
			eventBus,
			options,
			NullLogger<PaymentNoticeApprovalCTHandler>.Instance);

		var insertedAsDraft = await handler.HandleChangesAsync(
			[
				BuildReceiptChange(
					ChangeTrackingOperation.Insert,
					7002,
					state: 1,
					totalAmount: 125000m,
					receiptAmount: 125000m,
					new DateTime(2026, 6, 21),
					receiptGuid: "corevia-invoice-receipt-1001")
			]);
		var approvedLater = await handler.HandleChangesAsync(
			[
				BuildReceiptChange(
					ChangeTrackingOperation.Update,
					7002,
					state: 2,
					totalAmount: 125000m,
					receiptAmount: 125000m,
					new DateTime(2026, 6, 21),
					receiptGuid: "corevia-invoice-receipt-1001")
			]);

		Assert.Equal(0, insertedAsDraft);
		Assert.Equal(1, approvedLater);
		Assert.Single(eventBus.Published.OfType<PaymentNoticeApprovedIntegrationEvent>());
	}

	[Fact]
	public async Task Native_approved_payment_notice_does_not_publish_a_Corevia_accounting_event()
	{
		var eventBus = new DispatchingEventBus();
		var handler = new PaymentNoticeApprovalCTHandler(
			eventBus,
			Options.Create(new InvoiceApprovalOptions { ReceiptApprovedStateRef = 2 }),
			NullLogger<PaymentNoticeApprovalCTHandler>.Instance);

		var processed = await handler.HandleChangesAsync(
		[
			BuildReceiptChange(
				ChangeTrackingOperation.Update,
				7003,
				state: 2,
				totalAmount: 125000m,
				receiptAmount: 125000m,
				new DateTime(2026, 9, 15),
				receiptGuid: "sepidar-native-receipt-7003")
		]);

		Assert.Equal(0, processed);
		Assert.Empty(eventBus.Published.OfType<PaymentNoticeApprovedIntegrationEvent>());
	}

	private static ChangeTrackingChange BuildInvoiceChange(
		ChangeTrackingOperation operation,
		long invoiceId,
		int stateRef,
		decimal netPrice,
		DateTime date) => new()
		{
			EntityType = "Invoice",
			EntityId = invoiceId,
			Operation = operation,
			Version = [1, 2, 3],
			CapturedAt = DateTime.UtcNow,
			Data = new Dictionary<string, object?>
			{
				["StateRef"] = stateRef,
				["Number"] = 12345,
				["Date"] = date,
				["Description"] = "POS_ONLY",
				["CustomerRef"] = 501,
				["OrderRef"] = 801,
				["NetPrice"] = netPrice
			}
		};

	private static ChangeTrackingChange BuildReceiptChange(
		ChangeTrackingOperation operation,
		long receiptId,
		int state,
		decimal totalAmount,
		decimal receiptAmount,
		DateTime date,
		string receiptGuid) => new()
		{
			EntityType = "ApprovedReceipt",
			EntityId = receiptId,
			Operation = operation,
			Version = [4, 5, 6],
			CapturedAt = DateTime.UtcNow,
			Data = new Dictionary<string, object?>
			{
				["State"] = state,
				["Guid"] = receiptGuid,
				["Number"] = 9876,
				["Date"] = date,
				["TotalAmount"] = totalAmount,
				["ReceiptAmount"] = receiptAmount,
				["Description"] = "Approved payment notice"
			}
		};

	private sealed class DispatchingEventBus : IEventBus
	{
		private readonly Dictionary<Type, Func<object, CancellationToken, Task>> _handlers = [];

		public List<object> Published { get; } = [];

		public void WhenPublished<TEvent>(Func<TEvent, CancellationToken, Task> handler)
			where TEvent : IIntegrationEvent
			=> _handlers[typeof(TEvent)] = (evt, token) => handler((TEvent)evt, token);

		public async Task<bool> PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
			where TEvent : IIntegrationEvent
		{
			Published.Add(@event);
			if (_handlers.TryGetValue(typeof(TEvent), out var handler))
			{
				await handler(@event, cancellationToken);
			}

			return true;
		}

		public async Task<int> PublishManyAsync<TEvent>(
			IEnumerable<TEvent> events,
			CancellationToken cancellationToken = default)
			where TEvent : IIntegrationEvent
		{
			var count = 0;
			foreach (var @event in events)
			{
				if (await PublishAsync(@event, cancellationToken))
				{
					count++;
				}
			}

			return count;
		}
	}

	private sealed class FakeInvoiceRepository(Invoice invoice) : IInvoiceRepository
	{
		public Task<Invoice> CreateAsync(Invoice draft, CancellationToken cancellationToken) =>
			throw new NotSupportedException();

		public Task<IReadOnlyCollection<Invoice>> CreateBatchAsync(
			IReadOnlyCollection<Invoice> drafts,
			CancellationToken cancellationToken) =>
			throw new NotSupportedException();

		public Task<Invoice> CreateBasedOnQuotationAsync(string quotationId, CancellationToken cancellationToken) =>
			throw new NotSupportedException();

		public Task<Invoice?> GetByIdAsync(string id, CancellationToken cancellationToken) =>
			Task.FromResult(id == invoice.Id ? invoice : null);

		public Task<Invoice?> GetByIdWithItemsAsync(string id, CancellationToken cancellationToken) =>
			Task.FromResult(id == invoice.Id ? invoice : null);

		public Task RefreshAsync(CancellationToken cancellationToken) => Task.CompletedTask;

		public Task<IReadOnlyCollection<Invoice>> GetAllAsync(CancellationToken cancellationToken) =>
			Task.FromResult<IReadOnlyCollection<Invoice>>([invoice]);

		public Task<(IReadOnlyCollection<Invoice> Items, int TotalCount)> GetPagedAsync(
			string? customerId,
			string? orderId,
			bool? isPaid,
			DateTimeOffset? fromDate,
			DateTimeOffset? toDate,
			int pageNumber,
			int pageSize,
			CancellationToken cancellationToken) =>
			Task.FromResult<(IReadOnlyCollection<Invoice>, int)>(([invoice], 1));

		public Task<(IReadOnlyCollection<Invoice> Items, int TotalCount)> GetPagedFromCacheAsync(
			string? customerId,
			string? orderId,
			bool? isPaid,
			DateTimeOffset? fromDate,
			DateTimeOffset? toDate,
			int pageNumber,
			int pageSize,
			CancellationToken cancellationToken) =>
			Task.FromResult<(IReadOnlyCollection<Invoice>, int)>(([invoice], 1));
	}

	private sealed class FakeReceiptRepository(string receiptId) : IReceiptRepository
	{
		private readonly Dictionary<string, Receipt> _createdByIdempotencyKey = [];

		public int CreateCallCount { get; private set; }
		public Receipt? CreatedReceipt { get; private set; }

		public Task<Receipt> CreateBasedOnInvoiceAsync(Receipt receipt, CancellationToken cancellationToken)
		{
			if (!string.IsNullOrWhiteSpace(receipt.IdempotencyKey) &&
			    _createdByIdempotencyKey.TryGetValue(receipt.IdempotencyKey, out var existing))
			{
				return Task.FromResult(existing);
			}

			CreateCallCount++;
			CreatedReceipt = receipt;

			var created = new Receipt
			{
				Id = receiptId,
				IdempotencyKey = receipt.IdempotencyKey,
				InvoiceId = receipt.InvoiceId,
				Date = receipt.Date,
				Description = receipt.Description,
				Discount = receipt.Discount,
				IssueApprovedOnCreate = receipt.IssueApprovedOnCreate,
				SettleInvoiceRemainder = receipt.SettleInvoiceRemainder,
				ReceiptStateRef = receipt.ReceiptStateRef,
				PosRef = receipt.PosRef,
				Drafts = receipt.Drafts
			};

			if (!string.IsNullOrWhiteSpace(receipt.IdempotencyKey))
			{
				_createdByIdempotencyKey[receipt.IdempotencyKey] = created;
			}

			return Task.FromResult(created);
		}

		public Task<Receipt> CreateStandaloneAsync(Receipt receipt, CancellationToken cancellationToken) =>
			throw new NotSupportedException();

		public Task<Receipt> CreateBasedOnQuotationAsync(QuotationReceipt request, CancellationToken cancellationToken) =>
			throw new NotSupportedException();

		public Task<Receipt?> GetByQuotationIdAsync(string quotationId, CancellationToken cancellationToken) =>
			throw new NotSupportedException();
	}

	private sealed class FakePosServiceClient(PosInvoicePaymentStartResult result) : IPosServiceClient
	{
		public int CallCount { get; private set; }
		public PosInvoicePaymentRequest? LastRequest { get; private set; }

		public Task<PosInvoicePaymentStartResult> StartInvoicePaymentAsync(
			PosInvoicePaymentRequest request,
			CancellationToken cancellationToken = default)
		{
			CallCount++;
			LastRequest = request;
			return Task.FromResult(result);
		}
	}

	private sealed class CountingPosStartHandler(bool throwTransportFailure = false) : HttpMessageHandler
	{
		public int CallCount { get; private set; }
		public string LastBody { get; private set; } = string.Empty;

		protected override async Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request,
			CancellationToken cancellationToken)
		{
			CallCount++;
			LastBody = request.Content is null
				? string.Empty
				: await request.Content.ReadAsStringAsync(cancellationToken);
			if (throwTransportFailure)
			{
				throw new HttpRequestException("POS is unreachable.");
			}

			return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
		}
	}

	private sealed class InMemoryPendingPosPaymentStore : IPendingPosPaymentStore
	{
		private readonly Dictionary<string, PendingPosInvoicePayment> _byRequestId = [];
		private readonly Dictionary<string, PendingPosInvoicePayment> _byCallbackToken = [];

		public Task<PendingPosInvoicePayment?> GetByRequestIdAsync(
			string requestId,
			CancellationToken cancellationToken = default)
			=> Task.FromResult(_byRequestId.GetValueOrDefault(requestId));

		public Task<PendingPosInvoicePayment?> GetByCallbackTokenAsync(
			string callbackToken,
			CancellationToken cancellationToken = default)
			=> Task.FromResult(_byCallbackToken.GetValueOrDefault(callbackToken));

		public Task SavePendingAsync(
			PendingPosInvoicePayment payment,
			TimeSpan ttl,
			CancellationToken cancellationToken = default)
		{
			_byRequestId[payment.RequestId] = payment;
			_byCallbackToken[payment.CallbackToken] = payment;
			return Task.CompletedTask;
		}

		public Task MarkCompletedAsync(
			PendingPosInvoicePayment payment,
			TimeSpan ttl,
			CancellationToken cancellationToken = default)
		{
			var completed = payment with { Completed = true };
			_byRequestId[completed.RequestId] = completed;
			_byCallbackToken[completed.CallbackToken] = completed;
			return Task.CompletedTask;
		}

		public Task RemoveAsync(
			PendingPosInvoicePayment payment,
			CancellationToken cancellationToken = default)
		{
			_byRequestId.Remove(payment.RequestId);
			_byCallbackToken.Remove(payment.CallbackToken);
			return Task.CompletedTask;
		}
	}

	private sealed class FakePendingPosPaymentStore(PendingPosInvoicePayment? pending) : IPendingPosPaymentStore
	{
		public PendingPosInvoicePayment? LastCompleted { get; private set; }

		public Task<PendingPosInvoicePayment?> GetByRequestIdAsync(
			string requestId,
			CancellationToken cancellationToken = default)
			=> Task.FromResult(pending?.RequestId == requestId ? pending : null);

		public Task<PendingPosInvoicePayment?> GetByCallbackTokenAsync(
			string callbackToken,
			CancellationToken cancellationToken = default)
			=> Task.FromResult(pending?.CallbackToken == callbackToken ? pending : null);

		public Task SavePendingAsync(
			PendingPosInvoicePayment payment,
			TimeSpan ttl,
			CancellationToken cancellationToken = default)
			=> Task.CompletedTask;

		public Task MarkCompletedAsync(
			PendingPosInvoicePayment payment,
			TimeSpan ttl,
			CancellationToken cancellationToken = default)
		{
			LastCompleted = payment with { Completed = true };
			return Task.CompletedTask;
		}

		public Task RemoveAsync(
			PendingPosInvoicePayment payment,
			CancellationToken cancellationToken = default)
			=> Task.CompletedTask;
	}

	private sealed class FakeApprovedInvoiceReceiptService(string receiptId) : IApprovedInvoiceReceiptService
	{
		public int CreateCallCount { get; private set; }
		public string? LastInvoiceId { get; private set; }
		public string? LastRequestId { get; private set; }
		public string? LastTransactionReference { get; private set; }

		public Task<string> CreateApprovedReceiptAsync(
			string invoiceId,
			string requestId,
			string transactionReference,
			int? invoiceNumber,
			DateTime? paymentDate,
			decimal? paidAmount,
			CancellationToken cancellationToken = default,
			bool allowTestApproval = false)
		{
			CreateCallCount++;
			LastInvoiceId = invoiceId;
			LastRequestId = requestId;
			LastTransactionReference = transactionReference;
			return Task.FromResult(receiptId);
		}

		public Task<string> CreateInvoiceOnlyReceiptAsync(
			string invoiceId,
			int? invoiceNumber,
			DateTime? paymentDate,
			CancellationToken cancellationToken = default)
		{
			CreateCallCount++;
			LastInvoiceId = invoiceId;
			return Task.FromResult(receiptId);
		}
	}

	private sealed class TestHostEnvironment(string environmentName) : IHostEnvironment
	{
		public string EnvironmentName { get; set; } = environmentName;
		public string ApplicationName { get; set; } = "InvoiceService.Tests";
		public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
		public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; }
			= new Microsoft.Extensions.FileProviders.PhysicalFileProvider(AppContext.BaseDirectory);
	}

	private sealed class FakePaymentNoticeAccountingRepository(decimal initialCustomerRemaining)
		: IPaymentNoticeAccountingRepository
	{
		public Task EnsureInvoiceStageAsync(string invoiceId, CancellationToken cancellationToken)
			=> Task.CompletedTask;

		public Task EnsureReceiptStageAsync(string receiptId, string invoiceId, CancellationToken cancellationToken)
			=> Task.CompletedTask;

		private readonly HashSet<string> _appliedReceiptIds = [];

		public int ApplyCallCount { get; private set; }
		public decimal CustomerRemaining { get; private set; } = initialCustomerRemaining;
		public decimal LastAppliedAmount { get; private set; }
		public PaymentNoticeAccountingApplyRequest? LastRequest { get; private set; }

		public Task<PaymentNoticeAccountingApplyResult> ApplyApprovedPaymentNoticeAsync(
			PaymentNoticeAccountingApplyRequest request,
			CancellationToken cancellationToken)
		{
			ApplyCallCount++;
			LastRequest = request;

			var amount = request.ReceiptAmount > 0 ? request.ReceiptAmount : request.TotalAmount;
			if (_appliedReceiptIds.Add(request.ReceiptId))
			{
				CustomerRemaining -= amount;
				LastAppliedAmount = amount;
				return Task.FromResult(new PaymentNoticeAccountingApplyResult(
					true,
					request.InvoiceId,
					SepidarBusinessId.Customer(501),
					501,
					1501,
					amount));
			}

			return Task.FromResult(new PaymentNoticeAccountingApplyResult(
				false,
				request.InvoiceId,
				SepidarBusinessId.Customer(501),
				501,
				1501,
				amount));
		}
	}

	private static class SepidarBusinessId
	{
		public static string Invoice(int providerId)
			=> BusinessIdGenerator.ToBusinessId(ProviderNames.Sepidar, SepidarEntityNames.Invoice, providerId);

		public static string Receipt(int providerId)
			=> BusinessIdGenerator.ToBusinessId(ProviderNames.Sepidar, SepidarEntityNames.Receipt, providerId);

		public static string Customer(int providerId)
			=> BusinessIdGenerator.ToBusinessId(ProviderNames.Sepidar, SepidarEntityNames.Customer, providerId);
	}
}
