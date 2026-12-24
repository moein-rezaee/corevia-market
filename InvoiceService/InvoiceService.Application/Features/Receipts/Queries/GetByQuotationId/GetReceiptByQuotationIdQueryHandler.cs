using InvoiceService.Domain.Ports;
using MediatR;

namespace InvoiceService.Application.Features.Receipts.Queries.GetByQuotationId;

public sealed class GetReceiptByQuotationIdQueryHandler : IRequestHandler<GetReceiptByQuotationIdQuery, ReceiptStatusDto?>
{
    private readonly IReceiptRepository _repository;

    public GetReceiptByQuotationIdQueryHandler(IReceiptRepository repository)
    {
        _repository = repository;
    }

    public async Task<ReceiptStatusDto?> Handle(GetReceiptByQuotationIdQuery request, CancellationToken cancellationToken)
    {
        var receipt = await _repository.GetByQuotationIdAsync(request.QuotationId, cancellationToken).ConfigureAwait(false);
        return receipt is null ? null : new ReceiptStatusDto(receipt.Id);
    }
}
