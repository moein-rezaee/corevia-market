using InvoiceService.Domain.Clients;

namespace InvoiceService.Domain.Ports;

/// <summary>
/// کلاینت برای فراخوانی SepidarGateway و ثبت Invoice در سیستم سپیدار
/// </summary>
public interface ISepidarGatewayClient
{
    /// <summary>
    /// ثبت Invoice جدید در سپیدار از طریق SepidarGateway
    /// </summary>
    Task<SepidarInvoiceResponseDto> CreateInvoiceAsync(SepidarInvoiceRequestDto request, CancellationToken cancellationToken = default);
}
