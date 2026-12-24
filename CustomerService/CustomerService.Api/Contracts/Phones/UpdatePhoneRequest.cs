using CustomerService.Application.Features.Phones.Commands.Update;
using CustomerService.Domain.Entities;

namespace CustomerService.Api.Contracts.Phones;

public sealed class UpdatePhoneRequest
{
    public Guid? CustomerId { get; init; }
    public string Number { get; init; } = string.Empty;
    public bool IsPrimary { get; init; }
    public string? Description { get; init; }
    public CustomerPhoneType? Type { get; init; }

    public UpdatePhoneCommand ToCommand(Guid id) => new(id, CustomerId, Number, IsPrimary, Description, Type);
}
