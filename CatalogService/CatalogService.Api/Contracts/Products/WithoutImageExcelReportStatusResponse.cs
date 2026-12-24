namespace CatalogService.Api.Contracts.Products;

public sealed record WithoutImageExcelReportStatusResponse(
    string TrackId,
    string Status,
    string Message,
    string? DownloadUrl,
    DateTimeOffset RequestedAtUtc,
    DateTimeOffset? CompletedAtUtc);
