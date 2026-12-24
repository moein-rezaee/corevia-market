using CustomerService.Application.Features.Profiles.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Profiles.Commands.SignupRealCustomerProfile;

public sealed record SignupRealCustomerProfileCommand(
    string PhoneNumber,
    string FirstName,
    string? LastName,
    DateTimeOffset? BirthDate,
    string? NationalId,
    string? Email,
    Guid? CategoryId,
    Guid ProvinceId,
    Guid CityId,
    string AddressTitle,
    string Address,
    string? PostalCode,
    bool? IsMain,
    string? Description,
    double? Latitude,
    double? Longitude) : IRequest<SignupProfileDto>;
