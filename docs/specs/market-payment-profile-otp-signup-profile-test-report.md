[فارسی](./market-payment-profile-otp-signup-profile-test-report.fa.md)

# OTP Signup and Profile Test Report

## Summary
Phase 5 was implemented in CustomerService: self-service profile status, natural-person signup after OTP, city/province validation, and immutable person type during profile editing.

## Commands
- `dotnet build CustomerService/CustomerService.Application/CustomerService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
  - result: pass
  - note: one pre-existing nullability warning in `ValidateAddressOwnershipQueryHandler` was observed and is outside this phase.
- `dotnet build CustomerService/CustomerService.Api/CustomerService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
  - result: pass
  - warnings: zero

## Contract Review
- `GET /v1/api/Me/ProfileStatus` returns `requiredAction = signup` for an unknown verified phone.
- `POST /v1/api/Me/Customer` reads the phone only from the `phone` claim and does not accept `CustomerType` from the request.
- Signup creates only a natural person (`RealCustomer = 1`).
- `provinceId` and `cityId` are validated through the city repository, and mismatches are rejected with `invalid_city_province`.
- `PUT /v1/api/Me/Customer` rejects person-type changes with `customer_type_immutable`.
- real/legal update handlers preserve the current `PhoneNumber`.

## Limitations
- No separate automated test project existed in the repo, and this phase did not add one; executable verification is recorded through build and source-review contract evidence.
- No live Sepidar/Sepidar Gateway run was performed because external mutation remains a separate gate.

## Evidence Files
- [OTP signup/profile spec](./market-payment-profile-otp-signup-profile.md)

## Change Log
- 2026-06-16: Recorded phase 5 test report.
