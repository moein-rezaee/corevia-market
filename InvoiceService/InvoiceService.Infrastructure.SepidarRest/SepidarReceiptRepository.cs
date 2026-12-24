using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BusinessIdExtension.Abstractions;
using BusinessIdExtension.Core;
using ErrorHandling.Core.Exceptions;
using HttpClientRestExtension.Core;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using InvoiceService.Domain.Policies;
using InvoiceService.Infrastructure.Sepidar.Models;
using InvoiceService.Infrastructure.SepidarRest.Cache;
using Microsoft.Extensions.Logging;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace InvoiceService.Infrastructure.Sepidar;

internal sealed class SepidarReceiptRepository(
    SepidarClient client,
    IBusinessIdEncoder bid,
    InvoiceDataCache invoiceCache,
    ILogger<SepidarReceiptRepository> logger) : IReceiptRepository
{
    private readonly SepidarClient _client = client;
    private readonly IBusinessIdEncoder _bid = bid;
    private readonly InvoiceDataCache _invoiceCache = invoiceCache;
    private readonly ILogger<SepidarReceiptRepository> _logger = logger;

    public async Task<Receipt> CreateBasedOnInvoiceAsync(Receipt receipt, CancellationToken cancellationToken)
    {
        if (receipt.SettleInvoiceRemainder)
        {
            throw new NotImplementedFeatureException(
                "Invoice remainder settlement through SepidarDB tables is not implemented for the SepidarRest provider.");
        }

        var invoiceProviderId = BusinessIdGenerator.TryGetProviderId(
            ProviderNames.Sepidar,
            SepidarEntityNames.Invoice,
            receipt.InvoiceId);

        if (!invoiceProviderId.HasValue)
        {
            throw new BadRequestException("Invalid invoice business ID.", "InvalidInvoiceId");
        }

        var receiptDate = ReceiptDatePolicy.Normalize(receipt.Date);
        var drafts = receipt.Drafts.Select(d => new
        {
            Date = ReceiptDatePolicy.Normalize(d.Date == default ? receiptDate : d.Date),
            Description = d.Description,
            Number = d.Number,
            BankAccountID = ResolveProviderRef(d.BankAccountId, SepidarEntityNames.BankAccount) ?? 0,
            Amount = d.Amount
        }).ToArray();

        var payload = new
        {
            Guid = BuildReceiptGuid(receipt, invoiceProviderId.Value),
            Date = receiptDate,
            Description = receipt.Description,
            Discount = receipt.Discount,
            InvoiceID = invoiceProviderId.Value,
            CurrencyRef = ResolveProviderRef(receipt.CurrencyId, SepidarEntityNames.Currency),
            Draft = drafts,
            Drafts = drafts
        };

        string raw = string.Empty;

        try
        {
            raw = await _client.PostAsync("/v1/api/Receipts/BasedOnInvoice", payload, cancellationToken).ConfigureAwait(false);
            var model = JsonSerializer.Deserialize<SepidarReceiptModel>(raw, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (model is null)
            {
                throw new ExternalServiceException("Sepidar returned empty payload for receipt creation.");
            }

            var created = MapReceipt(model);
            await _invoiceCache.SetPaidStateAsync(receipt.InvoiceId!, isPaid: true, cancellationToken)
                .ConfigureAwait(false);
            return created;
        }
        catch (HttpRequestFailedException httpEx)
        {
            var errorBody = string.IsNullOrWhiteSpace(raw) ? httpEx.ResponseBody : raw;
            _logger.LogError(httpEx, "Failed to create receipt in Sepidar. Response: {Snippet}", Slice(errorBody));
            throw new ExternalServiceException("Failed to create receipt in Sepidar.", innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create receipt in Sepidar. Payload: {Snippet}", Slice(raw));
            throw;
        }
    }

    // The Woo quotation-receipt flow only targets the SepidarDB provider's
    // customer (see docs/specs/woo-quotation-receipt-flow.md, "SepidarRest is
    // outside this roadmap's active customer path"). Fail loudly rather than
    // silently no-op, per InvoiceService/AGENTS.md's mandatory-501 rule.
    public Task<Receipt> CreateBasedOnQuotationAsync(QuotationReceipt request, CancellationToken cancellationToken)
        => throw new NotImplementedFeatureException("Quotation-based receipt creation is not implemented for the SepidarRest provider.");

    // Quotations are not a concept on this provider's active customer path
    // (see docs/specs/woo-quotation-receipt-flow.md); honestly reporting "no
    // such receipt" is correct here, not a bug to fail loudly on.
    public Task<Receipt?> GetByQuotationIdAsync(string quotationId, CancellationToken cancellationToken)
        => Task.FromResult<Receipt?>(null);

    public async Task<Receipt> CreateStandaloneAsync(Receipt receipt, CancellationToken cancellationToken)
    {
        var customerProviderId = BusinessIdGenerator.TryGetProviderId(
            ProviderNames.Sepidar,
            SepidarEntityNames.Customer,
            receipt.CustomerId);

        if (!customerProviderId.HasValue)
        {
            throw new BadRequestException("Invalid customer business ID.", "InvalidCustomerId");
        }

        var receiptDate = ReceiptDatePolicy.Normalize(receipt.Date);
        var drafts = receipt.Drafts.Select(d => new
        {
            Date = ReceiptDatePolicy.Normalize(d.Date == default ? receiptDate : d.Date),
            Description = d.Description,
            Number = d.Number,
            BankAccountID = ResolveProviderRef(d.BankAccountId, SepidarEntityNames.BankAccount) ?? 0,
            Amount = d.Amount
        }).ToArray();

        var payload = new
        {
            Guid = BuildStandaloneReceiptGuid(receipt),
            Date = receiptDate,
            Description = receipt.Description,
            Discount = receipt.Discount,
            CustomerRef = customerProviderId.Value,
            CurrencyRef = ResolveProviderRef(receipt.CurrencyId, SepidarEntityNames.Currency),
            Draft = drafts,
            Drafts = drafts
        };

        string raw = string.Empty;

        try
        {
            raw = await _client.PostAsync("/v1/api/Receipts", payload, cancellationToken).ConfigureAwait(false);
            var model = JsonSerializer.Deserialize<SepidarReceiptModel>(raw, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (model is null)
            {
                throw new ExternalServiceException("Sepidar returned empty payload for standalone receipt creation.");
            }

            return MapReceipt(model);
        }
        catch (HttpRequestFailedException httpEx)
        {
            var errorBody = string.IsNullOrWhiteSpace(raw) ? httpEx.ResponseBody : raw;
            _logger.LogError(httpEx, "Failed to create standalone receipt in Sepidar. Response: {Snippet}", Slice(errorBody));
            throw new ExternalServiceException("Failed to create standalone receipt in Sepidar.", innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create standalone receipt in Sepidar. Payload: {Snippet}", Slice(raw));
            throw;
        }
    }

    private static int? ResolveProviderRef(string? businessId, string entity)
    {
        if (string.IsNullOrWhiteSpace(businessId))
        {
            return null;
        }

        return BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, entity, businessId);
    }

    private static string BuildReceiptGuid(Receipt receipt, int invoiceProviderId)
    {
        var key = string.IsNullOrWhiteSpace(receipt.IdempotencyKey)
            ? $"corevia-invoice-receipt-{invoiceProviderId}"
            : receipt.IdempotencyKey;

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        return $"corevia-{Convert.ToHexString(hash)[..28].ToLowerInvariant()}";
    }

    // Bug found before release (roadmap Feature 5, 2026-09-24): this call used
    // to always send Guid.NewGuid() here, unlike CreateBasedOnInvoiceAsync's own
    // BuildReceiptGuid above - meaning a retry of a standalone receipt request
    // (e.g. a caller that never got the response and retries) always created a
    // second, duplicate receipt in Sepidar. There is no natural per-request
    // reference id to fall back on here the way invoiceProviderId serves the
    // invoice-tied path, so a caller that wants idempotency must supply
    // Receipt.IdempotencyKey explicitly; a caller that omits it keeps getting
    // the old non-idempotent behavior (Guid.NewGuid()) rather than a fallback
    // key that could collide across genuinely different receipts.
    private static string BuildStandaloneReceiptGuid(Receipt receipt)
    {
        if (string.IsNullOrWhiteSpace(receipt.IdempotencyKey))
            return Guid.NewGuid().ToString();

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(receipt.IdempotencyKey));
        return $"corevia-{Convert.ToHexString(hash)[..28].ToLowerInvariant()}";
    }

    private Receipt MapReceipt(SepidarReceiptModel model)
    {
        var providerId = model.ReceiptID ?? 0;
        var drafts = model.Drafts?.Select(MapReceiptDraft).ToArray() ?? [];

        return new Receipt
        {
            Id = _bid.ToBusinessId(SepidarEntityNames.Receipt, providerId),
            Date = model.Date,
            Description = model.Description,
            Discount = model.Discount,
            InvoiceId = model.InvoiceID.HasValue ? _bid.ToBusinessId(SepidarEntityNames.Invoice, model.InvoiceID.Value) : null,
            CustomerId = model.CustomerRef.HasValue ? _bid.ToBusinessId(SepidarEntityNames.Customer, model.CustomerRef.Value) : null,
            CurrencyId = model.CurrencyRef.HasValue ? _bid.ToBusinessId(SepidarEntityNames.Currency, model.CurrencyRef.Value) : null,
            Drafts = drafts
        };
    }

    private ReceiptDraft MapReceiptDraft(SepidarReceiptDraftModel draft)
    {
        return new ReceiptDraft
        {
            Date = draft.Date,
            Description = draft.Description,
            Number = draft.Number,
            BankAccountId = _bid.ToBusinessId(SepidarEntityNames.BankAccount, draft.BankAccountID),
            Amount = draft.Amount
        };
    }

    private static string Slice(string? value, int maxLength = 512)
        => string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : (value.Length <= maxLength ? value : value[..maxLength]);
}
