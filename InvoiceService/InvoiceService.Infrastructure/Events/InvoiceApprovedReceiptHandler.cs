using EventBus.Abstractions;
using InvoiceService.Contracts.Events;
using InvoiceService.Domain.Clients;
using InvoiceService.Domain.Accounting;
using InvoiceService.Domain.Ports;
using InvoiceService.Infrastructure.CT;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InvoiceService.Infrastructure.Events;

internal sealed class InvoiceApprovedReceiptHandler(
	IInvoiceRepository invoiceRepository,
	IInvoiceAccountingWorkflow accountingWorkflow,
	Lazy<IPosServiceClient> posServiceClient,
	Lazy<IApprovedInvoiceReceiptService> approvedInvoiceReceiptService,
	IOptions<InvoiceApprovalOptions> options,
	IOptions<InvoiceAccountingOptions> accountingOptions,
	ILogger<InvoiceApprovedReceiptHandler> logger) : IEventHandler<InvoiceApprovedIntegrationEvent>
{
	private readonly IInvoiceRepository _invoiceRepository = invoiceRepository;
	private readonly IInvoiceAccountingWorkflow _accountingWorkflow = accountingWorkflow;
	private readonly Lazy<IPosServiceClient> _posServiceClient = posServiceClient;
	private readonly Lazy<IApprovedInvoiceReceiptService> _approvedInvoiceReceiptService = approvedInvoiceReceiptService;
	private readonly InvoiceApprovalOptions _options = options.Value;
	private readonly InvoiceAccountingOptions _accountingOptions = accountingOptions.Value;
	private readonly ILogger<InvoiceApprovedReceiptHandler> _logger = logger;

	public async Task HandleAsync(InvoiceApprovedIntegrationEvent @event, CancellationToken cancellationToken = default)
	{
		if (!_accountingOptions.IsCoreviaManaged(InvoiceAccountingStages.PaymentNotice))
		{
			await _accountingWorkflow
				.EnsureInvoiceStageAsync(@event.InvoiceId, cancellationToken)
				.ConfigureAwait(false);

			_logger.LogInformation(
				"Invoice approval continuation waits for the externally managed payment notice. InvoiceId={InvoiceId}, PaymentNoticeMode={PaymentNoticeMode}",
				@event.InvoiceId,
				_accountingOptions.GetStageMode(InvoiceAccountingStages.PaymentNotice));
			return;
		}

		var executionMode = ResolveExecutionMode(@event.Description);
		if (executionMode == InvoiceApprovalExecutionMode.Disabled)
		{
			_logger.LogDebug(
				"Invoice approval mechanism skipped because no configured execution key was found. InvoiceId={InvoiceId}, Description={Description}",
				@event.InvoiceId,
				@event.Description);
			return;
		}

		if (executionMode == InvoiceApprovalExecutionMode.ReceiptOnly)
		{
			if (!_options.CreateReceiptOnApproval)
			{
				_logger.LogDebug(
					"Receipt-only creation is disabled. InvoiceId={InvoiceId}",
					@event.InvoiceId);
				return;
			}

			var receiptId = await _approvedInvoiceReceiptService.Value
				.CreateInvoiceOnlyReceiptAsync(
					@event.InvoiceId,
					@event.Number,
					@event.Date,
					cancellationToken)
				.ConfigureAwait(false);

			_logger.LogInformation(
				"Receipt-only approval mode selected; direct receipt {ReceiptId} created without POS or payment gateway. InvoiceId={InvoiceId}",
				@event.InvoiceId,
				receiptId);
			return;
		}

		if (!_options.CreateReceiptOnApproval)
		{
			_logger.LogDebug(
				"Receipt creation on invoice approval is disabled. InvoiceId={InvoiceId}",
				@event.InvoiceId);
			return;
		}

		var posDeviceCode = ResolvePosDeviceCode(@event.Description);
		if (posDeviceCode is null)
		{
			_logger.LogWarning(
				"Approved invoice event skipped because no valid POS device could be resolved. InvoiceId={InvoiceId}, Description={Description}",
				@event.InvoiceId,
				@event.Description);
			return;
		}

		var invoice = await _invoiceRepository
			.GetByIdWithItemsAsync(@event.InvoiceId, cancellationToken)
			.ConfigureAwait(false);

		if (invoice is null)
		{
			_logger.LogWarning(
				"Approved invoice event skipped because invoice was not found. InvoiceId={InvoiceId}, EventId={EventId}",
				@event.InvoiceId,
				@event.EventId);
			return;
		}

		var amount = invoice.NetPrice > 0
			? Convert.ToDecimal(invoice.NetPrice.Value)
			: @event.NetPrice;

		if (amount <= 0)
		{
			_logger.LogWarning(
				"Approved invoice event skipped because invoice amount is zero. InvoiceId={InvoiceId}, EventId={EventId}",
				@event.InvoiceId,
				@event.EventId);
			return;
		}

		if (!_accountingOptions.AllowReceiptBeforeInvoiceVoucher)
		{
			await _accountingWorkflow
				.EnsureInvoiceStageAsync(@event.InvoiceId, cancellationToken)
				.ConfigureAwait(false);
		}

		var startResult = await _posServiceClient.Value
			.StartInvoicePaymentAsync(
				new PosInvoicePaymentRequest(
					CreatePosRequestId(@event.InvoiceId),
					@event.InvoiceId,
					@event.Number ?? invoice.Number,
					invoice.CustomerId ?? @event.CustomerId,
					amount,
					BuildDescription(@event.Number ?? invoice.Number),
					@event.Date ?? invoice.Date,
					posDeviceCode,
					_options.DefaultPaymentGatewayRef),
				cancellationToken)
			.ConfigureAwait(false);

		if (!startResult.Accepted)
		{
			_logger.LogWarning(
				"POS payment was not accepted for approved invoice {InvoiceId}. EventId={EventId}, Message={Message}",
				@event.InvoiceId,
				@event.EventId,
				startResult.Message);
			return;
		}

		_logger.LogInformation(
			"POS payment start sent for approved invoice {InvoiceId}. Mode={Mode}, EventId={EventId}, PosRequestId={PosRequestId}",
			@event.InvoiceId,
			executionMode,
			@event.EventId,
			startResult.RequestId);

		if (executionMode == InvoiceApprovalExecutionMode.PosAndPaymentGateway)
		{
			_logger.LogInformation(
				"Payment gateway/SMS scenario selected for approved invoice {InvoiceId}; gateway/SMS dispatch is pending implementation.",
				@event.InvoiceId);
		}
	}

	private static string CreatePosRequestId(string invoiceId)
		=> $"pos-{invoiceId}";

	private InvoiceApprovalExecutionMode ResolveExecutionMode(string? description)
	{
		if (string.IsNullOrWhiteSpace(description))
		{
			return InvoiceApprovalExecutionMode.Disabled;
		}

		if (ContainsKey(description, _options.ReceiptOnlyKey))
		{
			return InvoiceApprovalExecutionMode.ReceiptOnly;
		}

		if (ContainsKey(description, _options.PosOnlyKey))
		{
			return InvoiceApprovalExecutionMode.PosOnly;
		}

		return ContainsKey(description, _options.PosAndPaymentGatewayKey)
			? InvoiceApprovalExecutionMode.PosAndPaymentGateway
			: InvoiceApprovalExecutionMode.Disabled;
	}

	private static bool ContainsKey(string description, string? key)
		=> !string.IsNullOrWhiteSpace(key) && description.Contains(key, StringComparison.OrdinalIgnoreCase);

	private string? ResolvePosDeviceCode(string? description)
	{
		var devices = _options.PosDevices
			.Where(device => !string.IsNullOrWhiteSpace(device.Code))
			.ToArray();
		var selectedCode = ReadSelector(description, _options.PosDeviceKey);
		var selectedType = ReadSelector(description, _options.PosTypeKey);

		if (!string.IsNullOrWhiteSpace(selectedCode) && !string.IsNullOrWhiteSpace(selectedType))
		{
			_logger.LogWarning(
				"Invoice description contains both POS device and POS type selectors; only one selector is allowed. Description={Description}",
				description);
			return null;
		}

		if (devices.Length == 0)
		{
			var configuredDefault = TrimOrNull(_options.DefaultPosDeviceCode);
			if (!string.IsNullOrWhiteSpace(selectedType))
			{
				_logger.LogWarning(
					"POS type selector cannot be resolved because no POS devices are configured. Type={Type}",
					selectedType);
				return null;
			}

			if (!string.IsNullOrWhiteSpace(selectedCode))
			{
				return string.Equals(configuredDefault, selectedCode, StringComparison.OrdinalIgnoreCase)
					? configuredDefault
					: null;
			}

			return configuredDefault;
		}

		if (!string.IsNullOrWhiteSpace(selectedCode))
		{
			var selectedDevice = devices.FirstOrDefault(device =>
				string.Equals(device.Code.Trim(), selectedCode, StringComparison.OrdinalIgnoreCase))?.Code;
			if (selectedDevice is null)
			{
				_logger.LogWarning(
					"POS device selector does not match a configured device. DeviceCode={DeviceCode}",
					selectedCode);
			}

			return selectedDevice;
		}

		if (!string.IsNullOrWhiteSpace(selectedType))
		{
			var matches = devices
				.Where(device => string.Equals(device.Type.Trim(), selectedType, StringComparison.OrdinalIgnoreCase))
				.ToArray();
			if (matches.Length == 1)
			{
				return matches[0].Code;
			}

			_logger.LogWarning(
				"POS type selector resolved to {MatchCount} configured devices. The type must identify exactly one device. Type={Type}",
				matches.Length,
				selectedType);
			return null;
		}

		if (!string.IsNullOrWhiteSpace(_options.DefaultPosDeviceCode))
		{
			return devices.FirstOrDefault(device =>
				string.Equals(device.Code.Trim(), _options.DefaultPosDeviceCode.Trim(), StringComparison.OrdinalIgnoreCase))?.Code;
		}

		return devices.Length == 1 ? devices[0].Code : null;
	}

	private static string? ReadSelector(string? description, string? key)
	{
		if (string.IsNullOrWhiteSpace(description) || string.IsNullOrWhiteSpace(key))
		{
			return null;
		}

		foreach (var separator in new[] { ":", "=" })
		{
			var marker = key.Trim() + separator;
			var start = description.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
			if (start < 0)
			{
				continue;
			}

			start += marker.Length;
			var end = start;
			while (end < description.Length && !char.IsWhiteSpace(description[end]) && !";,|)".Contains(description[end]))
			{
				end++;
			}

			var value = description[start..end].Trim();
			return value.Length == 0 ? null : value;
		}

		return null;
	}

	private string BuildDescription(int? invoiceNumber)
		=> _options.ReceiptDescriptionTemplate.Replace(
			"{Number}",
			invoiceNumber?.ToString() ?? "unknown",
			StringComparison.Ordinal);

	private static string? TrimOrNull(string? value)
	{
		var trimmed = value?.Trim();
		return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
	}

}

internal enum InvoiceApprovalExecutionMode
{
	Disabled,
	ReceiptOnly,
	PosOnly,
	PosAndPaymentGateway
}
