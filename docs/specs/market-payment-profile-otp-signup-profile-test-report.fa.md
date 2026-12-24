[English](./market-payment-profile-otp-signup-profile-test-report.md)

# گزارش تست ثبت‌نام OTP و پروفایل

## Summary
فاز 5 روی CustomerService پیاده‌سازی شد: وضعیت پروفایل self-service، signup مشتری حقیقی بعد از OTP، اعتبارسنجی شهر/استان، و immutable بودن نوع شخص در ویرایش پروفایل.

## Commands
- `dotnet build CustomerService/CustomerService.Application/CustomerService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
  - نتیجه: pass
  - نکته: یک warning قدیمی nullability در `ValidateAddressOwnershipQueryHandler` دیده شد و خارج از scope این فاز است.
- `dotnet build CustomerService/CustomerService.Api/CustomerService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
  - نتیجه: pass
  - warning: صفر

## Contract Review
- `GET /v1/api/Me/ProfileStatus` برای phone verified ناشناس مقدار `requiredAction = signup` می‌دهد.
- `POST /v1/api/Me/Customer` شماره را فقط از claim `phone` می‌گیرد و `CustomerType` را از request قبول نمی‌کند.
- signup فقط مشتری حقیقی (`RealCustomer = 1`) می‌سازد.
- `provinceId` و `cityId` با repository شهر validate می‌شوند و mismatch با `invalid_city_province` رد می‌شود.
- `PUT /v1/api/Me/Customer` تلاش برای تغییر نوع شخص را با `customer_type_immutable` رد می‌کند.
- updateهای حقیقی/حقوقی مقدار `PhoneNumber` فعلی را حفظ می‌کنند.

## Limitations
- تست automated جداگانه در repo موجود نبود و در این فاز پروژه تست جدید اضافه نشد؛ verification اجرایی با build و source review contract ثبت شد.
- اجرای live روی Sepidar/Sepidar Gateway انجام نشد، چون mutation خارجی gate جدا دارد.

## Evidence Files
- [spec ثبت‌نام OTP و پروفایل](./market-payment-profile-otp-signup-profile.fa.md)

## Change Log
- 2026-06-16: گزارش تست فاز 5 ثبت شد.
