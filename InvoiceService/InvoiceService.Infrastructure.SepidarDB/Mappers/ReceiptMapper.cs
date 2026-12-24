using InvoiceService.Domain.Entities;
using InvoiceService.Infrastructure.SepidarDB.Helpers;
using InvoiceService.Infrastructure.SepidarDB.Models;

namespace InvoiceService.Infrastructure.SepidarDB.Mappers;

internal static class ReceiptMapper
{
	public static Receipt ToDomain(ReceiptEntity entity)
	{
		var drafts = entity.Drafts
		    .Select(d => new ReceiptDraft
		    {
			    Date = d.Date ?? default,
			    Description = d.Description,
			    Number = d.Number ?? string.Empty,
			    BankAccountId = d.BankAccountRef.HasValue ? SepidarBusinessId.BankAccount(d.BankAccountRef.Value) : string.Empty,
			    Amount = d.Amount ?? 0
		    })
		    .ToArray();

		return new Receipt
		{
			Id = SepidarBusinessId.Receipt(entity.ReceiptHeaderId),
			IdempotencyKey = entity.Guid,
			Date = entity.Date,
			Description = entity.Description,
			Discount = Convert.ToDouble(entity.Discount),
			Drafts = drafts
		};
	}

	public static IReadOnlyCollection<Receipt> ToDomain(IEnumerable<ReceiptEntity> entities)
	{
		return entities.Select(ToDomain).ToArray();
	}
}
