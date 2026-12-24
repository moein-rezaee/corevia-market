using BusinessIdExtension.Core;
using ErrorHandling.Core.Exceptions;
using InvoiceService.Application.Features.Receipts.Commands.CreateBasedOnInvoice;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using MediatR;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace InvoiceService.Application.Features.Receipts.Commands.CreateStandalone;

public sealed class CreateStandaloneReceiptCommandHandler : IRequestHandler<CreateStandaloneReceiptCommand, ReceiptDto>
{
    private readonly ICustomerResolver _customerResolver;
    private readonly IReceiptRepository _repository;

    public CreateStandaloneReceiptCommandHandler(ICustomerResolver customerResolver, IReceiptRepository repository)
    {
        _customerResolver = customerResolver;
        _repository = repository;
    }

    public async Task<ReceiptDto> Handle(CreateStandaloneReceiptCommand request, CancellationToken cancellationToken)
    {
        var customerId = await ResolveCustomerIdAsync(request, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            throw new BadRequestException("CustomerId could not be resolved for receipt.", "InvalidCustomerId");
        }

        var receipt = new Receipt
        {
            CustomerId = customerId,
            Date = request.Date,
            Description = request.Description,
            CurrencyId = request.CurrencyId,
            Discount = request.Discount,
            IdempotencyKey = request.IdempotencyKey,
            Drafts = request.Drafts.Select(d => new ReceiptDraft
            {
                Date = d.Date,
                Description = d.Description,
                Number = d.Number,
                BankAccountId = d.BankAccountId,
                Amount = d.Amount
            }).ToArray()
        };

        var created = await _repository.CreateStandaloneAsync(receipt, cancellationToken).ConfigureAwait(false);
        return new ReceiptDto(
            created.Id,
            created.Date,
            created.Description,
            created.Discount,
            created.InvoiceId ?? string.Empty,
            created.Drafts.Select(d => new ReceiptDraftDto(
                d.Date,
                d.Description,
                d.Number,
                d.BankAccountId,
                d.Amount)).ToArray());
    }

    private async Task<string?> ResolveCustomerIdAsync(
        CreateStandaloneReceiptCommand request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.CustomerId))
        {
            var providerCustomerId = BusinessIdGenerator.TryGetProviderId(
                ProviderNames.Sepidar,
                SepidarEntityNames.Customer,
                request.CustomerId);

            if (!providerCustomerId.HasValue)
            {
                throw new BadRequestException("Invalid customer business ID.", "InvalidCustomerId");
            }

            return request.CustomerId;
        }

        if (string.IsNullOrWhiteSpace(request.PhoneNumber))
        {
            return null;
        }

        return await _customerResolver
            .GetCustomerIdByPhoneAsync(request.PhoneNumber, cancellationToken)
            .ConfigureAwait(false);
    }
}
