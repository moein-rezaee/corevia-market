using InvoiceService.Domain.Accounting;
using Xunit;

namespace InvoiceService.Infrastructure.Tests;

public sealed class QuotationReceiptFlowOptionsTests
{
    [Fact]
    public void New_flow_and_all_stages_are_disabled_by_default()
    {
        var options = new QuotationReceiptFlowOptions();

        Assert.False(options.Enabled);
        Assert.Equal(InvoiceAccountingStageModes.Disabled,
            options.GetStageMode(QuotationReceiptStages.Receipt));
        Assert.False(options.TryGetGateway("gateway-a", out _));
    }

    [Fact]
    public void Gateway_requires_all_five_explicit_references()
    {
        var options = new QuotationReceiptFlowOptions
        {
            Enabled = true,
            Gateways = new()
            {
                ["gateway-a"] = new GatewayReceiptAccountMapping
                {
                    PosRef = 1,
                    DebitAccountSLRef = 2,
                    DebitDLRef = 3,
                    CreditAccountSLRef = 4
                }
            }
        };

        Assert.False(options.TryGetGateway("gateway-a", out _));
        options.Gateways["gateway-a"].CreditDLRef = 5;
        Assert.True(options.TryGetGateway("gateway-a", out var mapping));
        Assert.Equal(5, mapping!.CreditDLRef);
    }

    [Fact]
    public void Payment_registration_mode_defaults_to_receipt_pos_and_requires_matching_reference()
    {
        var options = new QuotationReceiptFlowOptions
        {
            Enabled = true,
            Gateways = new()
            {
                // Default mode is ReceiptPos; supplying only BankAccountRef (the ReceiptDraft
                // reference) must fail closed rather than silently accepting it.
                ["gateway-a"] = new GatewayReceiptAccountMapping
                {
                    BankAccountRef = 1,
                    DebitAccountSLRef = 2,
                    DebitDLRef = 3,
                    CreditAccountSLRef = 4,
                    CreditDLRef = 5
                }
            }
        };

        Assert.False(options.TryGetGateway("gateway-a", out _));

        options.Gateways["gateway-a"].PaymentRegistrationMode = QuotationReceiptPaymentRegistrationModes.ReceiptDraft;
        Assert.True(options.TryGetGateway("gateway-a", out var mapping));
        Assert.Equal(QuotationReceiptPaymentRegistrationModes.ReceiptDraft, mapping!.ResolveRegistrationMode(options.DefaultPaymentRegistrationMode));
    }

    [Fact]
    public void Unknown_stage_mode_fails_closed()
    {
        var options = new QuotationReceiptFlowOptions
        {
            StageModes = new() { [QuotationReceiptStages.ReceiptVoucher] = "future-mode" }
        };

        Assert.Equal(InvoiceAccountingStageModes.Disabled,
            options.GetStageMode(QuotationReceiptStages.ReceiptVoucher));
    }
}
