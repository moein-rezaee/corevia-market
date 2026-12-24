using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using MediatR;

namespace InvoiceService.Application.Features.Receipts.Commands.CreateBasedOnInvoice;

public sealed class CreateReceiptBasedOnInvoiceCommandHandler : IRequestHandler<CreateReceiptBasedOnInvoiceCommand, ReceiptDto>
{
    private readonly IReceiptRepository _repository;

    public CreateReceiptBasedOnInvoiceCommandHandler(IReceiptRepository repository)
    {
        _repository = repository;
    }

    public async Task<ReceiptDto> Handle(CreateReceiptBasedOnInvoiceCommand request, CancellationToken cancellationToken)
    {
        var receipt = new Receipt
        {
            InvoiceId = request.InvoiceId,
            Date = request.Date,
            Description = request.Description,
            Discount = request.Discount,
            Drafts = request.Drafts.Select(d => new ReceiptDraft
            {
                Date = d.Date,
                Description = d.Description,
                Number = d.Number,
                BankAccountId = d.BankAccountId,
                Amount = d.Amount
            }).ToArray()
        };

        var created = await _repository.CreateBasedOnInvoiceAsync(receipt, cancellationToken).ConfigureAwait(false);
        return MapToDto(created);
    }

    private static ReceiptDto MapToDto(Receipt receipt)
    {
        return new ReceiptDto(
            receipt.Id,
            receipt.Date,
            receipt.Description,
            receipt.Discount,
            receipt.InvoiceId,
            receipt.Drafts.Select(d => new ReceiptDraftDto(
                d.Date,
                d.Description,
                d.Number,
                d.BankAccountId,
                d.Amount
            )).ToArray()
        );
    }
}

