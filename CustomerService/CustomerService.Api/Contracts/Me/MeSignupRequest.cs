using CustomerService.Application.Features.Profiles.Commands.SignupRealCustomerProfile;

namespace CustomerService.Api.Contracts.Me;

public sealed class MeSignupRequest
{
    public string FirstName { get; init; } = string.Empty;
    public string? LastName { get; init; }
    public DateTimeOffset? BirthDate { get; init; }
    public string? NationalId { get; init; }
    public string? Email { get; init; }
    public Guid? CategoryId { get; init; }
    public Guid ProvinceId { get; init; }
    public Guid CityId { get; init; }
    public string AddressTitle { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public string? PostalCode { get; init; }
    public bool? IsMain { get; init; }
    public string? Description { get; init; }
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }

    public SignupRealCustomerProfileCommand ToCommand(string phoneNumber)
        => new(
            phoneNumber,
            FirstName,
            LastName,
            BirthDate,
            NationalId,
            Email,
            CategoryId,
            ProvinceId,
            CityId,
            AddressTitle,
            Address,
            PostalCode,
            IsMain,
            Description,
            Latitude,
            Longitude);
}
