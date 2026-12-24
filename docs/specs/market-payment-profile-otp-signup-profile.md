[فارسی](./market-payment-profile-otp-signup-profile.fa.md)

# OTP Signup and Profile Backend Contract

## Purpose
This spec closes phase 5 of the market payment/profile roadmap. The phase turns a verified but unknown phone into a natural-person customer profile and prevents person-type changes during profile editing.

## Scope
- In scope: profile status contract, unknown-user signup after OTP, natural-person form with province, city, and address, and immutable person type.
- Out of scope: signup UI, Identity seed data, SMS, external deploy, and direct Sepidar mutation outside CustomerService.

## Sepidar Alignment
- Sepidar Gateway documentation and the Sepidar PDF model customer fields as `PhoneNumber`, `CustomerType`, `NationalID`, `EconomicCode`, `GroupingRef`, and `Addresses` with `CityRef`/`Address`.
- CustomerService remains the owner of Sepidar mapping; the UI does not send raw Sepidar identifiers such as `CityRef`, `GroupingRef`, or numeric customer ids.
- Signup accepts `ProvinceId` and `CityId` business ids; the handler verifies that the selected city belongs to the selected province and then creates the address through the address repository.
- To preserve the existing CustomerService rule, raw customer create/update does not accept address or phone arrays. Self-service signup is a `Me` workflow that creates the real customer with the verified `PhoneNumber`, then creates the primary address separately.

## Contracts
- `GET /v1/api/Me/ProfileStatus`
  - auth: `CustomerSelf`
  - response:
    - `phoneVerified: bool`
    - `hasCustomer: bool`
    - `isProfileComplete: bool`
    - `requiredAction: "verify_phone" | "signup" | "complete_profile" | "none"`
    - `customerType: 1 | 2 | null`
    - `isCustomerTypeEditable: false`
- `POST /v1/api/Me/Customer`
  - auth: `CustomerSelf`
  - reads the mobile number only from the `phone` claim.
  - request:
    - `firstName` required, max 200 characters
    - `lastName` optional, max 200 characters
    - `birthDate` optional
    - `nationalId` optional, exactly 10 digits
    - `email` optional
    - `categoryId` optional
    - `provinceId` required
    - `cityId` required and must belong to `provinceId`
    - `addressTitle` required
    - `address` required
    - `postalCode` optional, 5 to 10 digits
    - `isMain` optional; the workflow defaults it to `true`
    - `description`, `latitude`, and `longitude` optional
  - response: `201 Created` with `SignupProfileDto { customer, address }`
  - customer type is always `RealCustomer = 1` and is not accepted from the request.
- `PUT /v1/api/Me/Customer`
  - updates the existing profile.
  - if the payload tries to change `CustomerType` to a value different from the current type, the API returns `customer_type_immutable`.
  - update handlers preserve the existing `PhoneNumber` so the verified phone is not cleared in Sepidar.

## State Model
| Step | Owner | State |
| --- | --- | --- |
| OTP succeeds | Identity/OTP | user token has `phone` claim |
| profile status without phone | CustomerService | `requiredAction = verify_phone` |
| profile status with unknown phone | CustomerService | `requiredAction = signup` |
| signup | CustomerService | real customer is created with verified phone, then address is created |
| incomplete profile | CustomerService | `requiredAction = complete_profile` |
| complete profile | CustomerService | `requiredAction = none` |
| edit person type | CustomerService | rejected with `customer_type_immutable` |

## Validation / Verification
- `dotnet build CustomerService/CustomerService.Application/CustomerService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build CustomerService/CustomerService.Api/CustomerService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- source review:
  - `SignupRealCustomerProfileCommandHandler`
  - `MeController.GetProfileStatus`
  - `MeController.Signup`
  - `MeController.UpdateCustomer`
  - `UpdateRealCustomerCommandHandler`
  - `UpdateLegalCustomerCommandHandler`

## Evidence
- [OTP signup/profile test report](./market-payment-profile-otp-signup-profile-test-report.md)

## Change Log
- 2026-06-16: Added phase 5 signup/profile backend contract and evidence.

## Ownership
Product Engineering
