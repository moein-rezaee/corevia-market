[English](./market-payment-profile-otp-signup-profile.md)

# قرارداد backend ثبت‌نام OTP و پروفایل

## Purpose
این spec فاز 5 رودمپ پرداخت/پروفایل مارکت را می‌بندد. هدف این فاز، تبدیل شماره verified ولی ناشناس به پروفایل مشتری حقیقی و جلوگیری از تغییر نوع شخص در ویرایش پروفایل است.

## Scope
- داخل scope: contract وضعیت پروفایل، signup کاربر ناشناس بعد از OTP، فرم مشتری حقیقی با استان، شهر و آدرس، و immutable بودن نوع شخص.
- خارج از scope: UI signup، seed data ایدنتیتی، SMS، deploy خارجی و mutation مستقیم Sepidar خارج از مسیر CustomerService.

## Sepidar Alignment
- مستند Sepidar Gateway و PDF سپیدار برای customer از فیلدهای `PhoneNumber`، `CustomerType`، `NationalID`، `EconomicCode`، `GroupingRef` و `Addresses` با `CityRef`/`Address` استفاده می‌کند.
- CustomerService همچنان مالک mapping به Sepidar است و UI هیچ شناسه خام Sepidar مثل `CityRef`، `GroupingRef` یا customer numeric id ارسال نمی‌کند.
- فرم signup مقدار `ProvinceId` و `CityId` business-id می‌گیرد؛ handler اعتبارسنجی می‌کند که شهر در استان انتخاب‌شده باشد و سپس address را از مسیر repository آدرس ثبت می‌کند.
- برای رعایت rule موجود CustomerService، create/update خام مشتری آرایه آدرس/تلفن نمی‌گیرد؛ signup self-service یک workflow سطح `Me` است که اول مشتری حقیقی را با `PhoneNumber` verified می‌سازد و سپس آدرس اصلی را جدا ثبت می‌کند.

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
  - شماره موبایل را فقط از claim `phone` می‌گیرد.
  - request:
    - `firstName` الزامی، حداکثر 200 کاراکتر
    - `lastName` اختیاری، حداکثر 200 کاراکتر
    - `birthDate` اختیاری
    - `nationalId` اختیاری، دقیقاً 10 رقم
    - `email` اختیاری
    - `categoryId` اختیاری
    - `provinceId` الزامی
    - `cityId` الزامی و باید متعلق به `provinceId` باشد
    - `addressTitle` الزامی
    - `address` الزامی
    - `postalCode` اختیاری، 5 تا 10 رقم
    - `isMain` اختیاری؛ پیش‌فرض workflow مقدار `true` است
    - `description`, `latitude`, `longitude` اختیاری
  - response: `201 Created` با `SignupProfileDto { customer, address }`
  - نوع مشتری همیشه `RealCustomer = 1` است و از request گرفته نمی‌شود.
- `PUT /v1/api/Me/Customer`
  - ویرایش اطلاعات پروفایل موجود را انجام می‌دهد.
  - اگر payload تلاش کند `CustomerType` را به مقداری متفاوت از نوع فعلی تغییر دهد، خطای `customer_type_immutable` برمی‌گردد.
  - handlerهای update مقدار `PhoneNumber` موجود را حفظ می‌کنند تا شماره verified در Sepidar پاک نشود.

## State Model
| Step | Owner | State |
| --- | --- | --- |
| OTP موفق | Identity/OTP | token کاربر claim `phone` دارد |
| profile status بدون phone | CustomerService | `requiredAction = verify_phone` |
| profile status با phone ناشناس | CustomerService | `requiredAction = signup` |
| signup | CustomerService | مشتری حقیقی با phone verified و سپس address ساخته می‌شود |
| پروفایل ناقص | CustomerService | `requiredAction = complete_profile` |
| پروفایل کامل | CustomerService | `requiredAction = none` |
| ویرایش نوع شخص | CustomerService | رد با `customer_type_immutable` |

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
- [گزارش تست ثبت‌نام OTP و پروفایل](./market-payment-profile-otp-signup-profile-test-report.fa.md)

## Change Log
- 2026-06-16: contract و evidence فاز 5 برای signup/profile backend اضافه شد.

## Ownership
Product Engineering
