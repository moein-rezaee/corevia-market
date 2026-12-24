namespace CustomerService.Domain.Entities;

public sealed record CustomerCategory
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public long Code { get; init; }
}
