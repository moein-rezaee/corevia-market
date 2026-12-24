namespace BasketService.Domain.Ports;

public interface ICustomerService
{
    Task<bool> ValidateAddressOwnershipAsync(string userId, Guid addressId, CancellationToken cancellationToken);
    Task<string?> GetCustomerIdByPhoneAsync(string phoneNumber, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Guid>> GetAddressIdsByPhoneAsync(string phoneNumber, CancellationToken cancellationToken);
}

public sealed record AddressInfo(
    Guid Id,
    Guid? CustomerId,
    string Title,
    bool IsMain,
    string Address);
