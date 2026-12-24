namespace OrderService.Infrastructure.SepidarDB.Models;

/// <summary>
/// Sepidar's "additional information" row (FMK.ExtraData) of a document. The "توضیحات" box of the
/// "اطلاعات تکمیلی" tab of a pre-invoice is its <see cref="Note"/>, keyed by the document's entity
/// type name and id. Only the columns this service writes are mapped; every other column is nullable.
/// </summary>
internal sealed class ExtraDataEntity
{
	/// <summary>The entity type name Sepidar uses for a pre-invoice (SLS.Quotation).</summary>
	public const string QuotationEntityType = "SG.Sales.InvoiceManagement.Common.DsQuotation";

	public int ExtraDataId { get; set; }
	public string EntityTypeName { get; set; } = string.Empty;
	public int EntityRef { get; set; }
	public string? Note { get; set; }
	public int Version { get; set; } = 1;
}
