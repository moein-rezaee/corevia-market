using InvoiceService.Domain.Accounting;
using Xunit;

namespace InvoiceService.Infrastructure.Tests;

public sealed class InvoiceAccountingOptionsTests
{
	[Fact]
	public void Receipt_before_invoice_voucher_is_disabled_by_default()
	{
		var options = new InvoiceAccountingOptions();

		Assert.False(options.AllowReceiptBeforeInvoiceVoucher);
	}

	[Fact]
	public void Receipt_before_invoice_voucher_is_customer_configurable()
	{
		var options = new InvoiceAccountingOptions
		{
			AllowReceiptBeforeInvoiceVoucher = true
		};

		Assert.True(options.AllowReceiptBeforeInvoiceVoucher);
	}

	[Fact]
	public void Legacy_stages_map_to_corevia_managed()
	{
		var options = new InvoiceAccountingOptions
		{
			Stages = [InvoiceAccountingStages.ReceiptVoucher]
		};

		Assert.Equal(
			InvoiceAccountingStageModes.CoreviaManaged,
			options.GetStageMode(InvoiceAccountingStages.ReceiptVoucher));
		Assert.Equal(
			InvoiceAccountingStageModes.Disabled,
			options.GetStageMode(InvoiceAccountingStages.InvoiceVoucher));
	}

	[Fact]
	public void Explicit_stage_mode_overrides_legacy_stage_list()
	{
		var options = new InvoiceAccountingOptions
		{
			Stages = [InvoiceAccountingStages.InvoiceVoucher],
			StageModes = new()
			{
				[InvoiceAccountingStages.InvoiceVoucher] = InvoiceAccountingStageModes.ExternalRequiredWait
			}
		};

		Assert.Equal(
			InvoiceAccountingStageModes.ExternalRequiredWait,
			options.GetStageMode(InvoiceAccountingStages.InvoiceVoucher));
		Assert.True(options.IsExternallyManaged(InvoiceAccountingStages.InvoiceVoucher));
		Assert.False(options.IsCoreviaManaged(InvoiceAccountingStages.InvoiceVoucher));
	}

	[Fact]
	public void Unknown_mode_is_safe_and_disables_stage()
	{
		var options = new InvoiceAccountingOptions
		{
			StageModes = new()
			{
				[InvoiceAccountingStages.PaymentNotice] = "future-mode"
			}
		};

		Assert.Equal(
			InvoiceAccountingStageModes.Disabled,
			options.GetStageMode(InvoiceAccountingStages.PaymentNotice));
	}
}
