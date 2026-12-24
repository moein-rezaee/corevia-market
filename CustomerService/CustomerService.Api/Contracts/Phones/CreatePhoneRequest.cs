using CustomerService.Application.Features.Phones.Commands.Create;
using CustomerService.Domain.Entities;

namespace CustomerService.Api.Contracts.Phones;

public sealed class CreatePhoneRequest
{
    public Guid? CustomerId { get; init; }
    public string Number { get; init; } = string.Empty;
    public bool IsPrimary { get; init; }
    public string? Description { get; init; }
    public CustomerPhoneType? Type { get; init; }

    public CreatePhoneCommand ToCommand() => new(CustomerId, Number, IsPrimary, Description, Type);
}
