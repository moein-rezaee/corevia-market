[فارسی](./NAMING_CONVENTIONS.fa.md)

# 📝 Naming Conventions & Code Style Guide


## Backend C# Conventions

### Files & Folders

| Item | Pattern | Example | Status |
|------|---------|---------|--------|
| Project Names | `<ServiceName>.<Layer>` | `PaymentService.Application` | ✅ |
| Folder Names | `PascalCase` | `Features`, `Commands`, `Queries` | ✅ |
| File Names | `PascalCase` | `CreatePaymentHandler.cs` | ✅ |
| Class Names | `PascalCase` | `PaymentService`, `CreatePaymentCommand` | ✅ |
| Method Names | `PascalCase` | `StartPaymentAsync()` | ✅ |
| Property Names | `PascalCase` | `PaymentId`, `Amount` | ✅ |
| Variable Names | `camelCase` | `paymentId`, `amount` | ✅ |
| Constants | `UPPER_SNAKE_CASE` | `MAX_AMOUNT` | ✅ |
| Private Fields | `_camelCase` | `_paymentRepository` | ✅ |
| Interface Names | `I<PascalCase>` | `IPaymentGateway`, `IRepository<T>` | ✅ |
| Enum Names | `PascalCase` | `PaymentStatus`, `PaymentProvider` | ✅ |
| Enum Members | `PascalCase` | `Succeeded`, `Failed` | ✅ |
| DTO Class Names | `<Entity>Dto` or `<Entity><Operation>Request` | `PaymentDto`, `CreatePaymentRequest` | ⚠️ INCONSISTENT |
| Event Names | `<Action>Occurred` | `PaymentSucceeded` | ✅ |
| Exception Names | `<Reason>Exception` | `PaymentFailedException` | ✅ |

**Issues Found**:
- Some DTOs use `Dto` suffix (e.g., `PaymentDto`)
- Some use `Request`/`Response` suffix (e.g., `CreatePaymentRequest`)
- Some use neither (e.g., `Payment`)

**Fix**: Standardize to:
- Request DTOs: `Create<Entity>Request`, `Update<Entity>Request`
- Response DTOs: `<Entity>Response` or `<Entity>Dto`
- Query: `<Entity>Dto` (for read operations)

---

### CQRS Folder Structure

**Standard Pattern**:

```
Features/
├── Entity/
│   ├── Commands/
│   │   ├── CreateEntity/
│   │   │   ├── CreateEntityCommand.cs
│   │   │   ├── CreateEntityRequest.cs
│   │   │   └── CreateEntityCommandHandler.cs
│   │   ├── UpdateEntity/
│   │   ├── DeleteEntity/
│   │   └── EntityCommandValidator.cs
│   ├── Queries/
│   │   ├── GetEntityById/
│   │   │   ├── GetEntityByIdQuery.cs
│   │   │   ├── GetEntityByIdResponse.cs
│   │   │   └── GetEntityByIdQueryHandler.cs
│   │   ├── GetPaged/
│   │   └── EntityQueryValidator.cs
│   ├── DTOs/
│   │   ├── EntityDto.cs
│   │   ├── EntityResponse.cs
│   │   └── EntityMappers.cs
│   └── Events/
│       └── EntityCreatedEvent.cs
```

**Naming**:
- Query: `Get<Entity><Qualifier>Query` → e.g., `GetPaymentByIdQuery`
- Command: `<Action><Entity>Command` → e.g., `CreatePaymentCommand`
- Handler: `<Command/Query>Handler` → e.g., `CreatePaymentCommandHandler`
- Request: `<Action><Entity>Request` → e.g., `CreatePaymentRequest`
- Response: `<Entity>Response` or `<Entity>Dto` → e.g., `PaymentResponse`

**Status**: ⚠️ MOSTLY COMPLIANT (some naming variations)

---

### Namespace Conventions

**Pattern**: `<RootNamespace>.<Layer>.<Feature>.<SubFeature>`

**Examples**:
```csharp
namespace PaymentService.Api.Controllers { }
namespace PaymentService.Application.Features.Payment.Commands.CreatePayment { }
namespace PaymentService.Application.Features.Payment.Queries.GetPaymentById { }
namespace PaymentService.Domain.Entities { }
namespace PaymentService.Domain.Ports { }
namespace PaymentService.Infrastructure.Data { }
namespace PaymentService.Infrastructure.Providers.Sep { }
```

**Status**: ✅ COMPLIANT

---

### API Endpoint Conventions

**Pattern**: `/v1/api/<Controller>/<Action>`

**Examples**:
```
POST   /v1/api/Payment
POST   /v1/api/Payment/Verify
POST   /v1/api/Payment/Callback/Sep
GET    /v1/api/Payment/{id}
GET    /v1/api/Me/Payments
PUT    /v1/api/Payment/{id}
DELETE /v1/api/Payment/{id}
```

**Rules**:
- Version prefix: lowercase `v1`
- `api` keyword: lowercase
- Controller name: PascalCase
- Action name: PascalCase
- ID parameter: lowercase `id` in route template

**Status**: ✅ COMPLIANT

---

### Database Naming

| Item | Pattern | Example |
|------|---------|---------|
| Table Names | `PascalCase` (singular) | `Payment`, `PaymentTransaction` |
| Column Names | `PascalCase` | `PaymentId`, `Amount`, `Status` |
| Foreign Keys | `<EntityName>Id` | `PaymentId`, `UserId` |
| Indexes | `IX_<TableName>_<Column>` | `IX_Payment_Status` |
| Constraints | `PK_<TableName>` | `PK_Payment` |

**Status**: ✅ COMPLIANT

---

### Exception Handling

**Pattern**: `<Reason>Exception extends ServiceException`

**Examples**:
```csharp
public class PaymentNotFoundException : ServiceException
public class InvalidPaymentAmountException : ServiceException
public class PaymentGatewayException : ServiceException
public class DuplicatePaymentException : ServiceException
```

**Status**: ✅ COMPLIANT

---

## Frontend Vue 3 Conventions

### Files & Folders

| Item | Pattern | Example | Status |
|------|---------|---------|--------|
| Component Files | `PascalCase.vue` | `PaymentCard.vue` | ✅ |
| Composable Files | `use<Name>.ts` | `usePayment.ts`, `useCart.ts` | ✅ |
| Store Files | `<storeName>.ts` | `auth.ts`, `cart.ts` | ⚠️ NOT IMPLEMENTED |
| Type Files | `<domain>.ts` | `payment.ts`, `cart.ts` | ⚠️ SCATTERED |
| Utils Files | `<utility>.ts` | `formatCurrency.ts` | ⚠️ SCATTERED |
| Test Files | `<name>.spec.ts` | `useCart.spec.ts` | ❌ MISSING |
| Style Files | `<component>.module.css` | `PaymentCard.module.css` | ⚠️ |
| Router Files | `index.ts` | (auto-generated) | ✅ |

---

### Component Naming

**Atomic Design Pattern**:

| Category | Prefix | Example | Location |
|----------|--------|---------|----------|
| **Atoms** | (none) | Button, Badge, Icon | `components/Atoms/` |
| **Molecules** | (none) | FormField, Card, Modal | `components/Molecules/` |
| **Organisms** | (none) | ProductList, CartSummary | `components/Organisms/` |
| **Templates** | (none) | DefaultLayout, CheckoutLayout | `components/Templates/` |
| **Page Components** | (none) | auto from `pages/` | `pages/` |
| **Feature Components** | (auto) | In feature folder | `features/*/components/` |

**Examples**:

```
✅ GOOD:
components/
├── Atoms/
│   ├── Button.vue           (single responsibility)
│   ├── Input.vue
│   ├── Badge.vue
│   └── Icon.vue
├── Molecules/
│   ├── FormField.vue        (compound: Label + Input)
│   ├── Card.vue
│   ├── Pagination.vue
│   └── Breadcrumb.vue
└── Organisms/
    ├── ProductCard.vue      (complex: Product + Actions)
    ├── ProductGrid.vue      (list of cards)
    ├── CartList.vue
    └── Navbar.vue

❌ BAD:
components/
├── Button.vue               (no category)
├── ProductCard.vue          (mixed levels)
├── auth/
│   └── LoginOtpFlow.vue     (should be in features/auth)
└── cart/
    └── CartItem.vue         (should be in features/cart)
```

**Status**: ❌ NOT COMPLIANT (needs restructuring)

---

### Composable Naming

**Pattern**: `use<Feature><Qualifier>`

**Examples**:

```typescript
// ✅ GOOD
export const useCart = () => { }           // Main feature hook
export const useCartItems = () => { }      // Specific aspect
export const useCheckoutForm = () => { }   // Feature + form
export const usePayment = () => { }        // Feature hook
export const usePaymentVerify = () => { }  // Specific operation

// ❌ BAD
export const fetchCart = () => { }         (should be useCart)
export const getCart = () => { }           (should be useCart)
export const handlePayment = () => { }     (should be usePayment)
```

**Return Pattern**:

```typescript
export const useCart = () => {
  // State
  const items = ref<CartItem[]>([])
  const total = computed(() => {
    return items.value.reduce((sum, item) => sum + item.price, 0)
  })

  // Methods
  const addItem = (item: CartItem) => { }
  const removeItem = (id: string) => { }
  const clearCart = () => { }

  // Load data
  onMounted(async () => {
    items.value = await loadCart()
  })

  return {
    // State
    items: readonly(items),
    total,

    // Methods
    addItem,
    removeItem,
    clearCart,
  }
}
```

**Status**: ⚠️ PARTIALLY COMPLIANT (missing some hooks)

---

### Type/Interface Naming

**Pattern**: `<Name><Qualifier> or I<Name>`

**Examples**:

```typescript
// ✅ GOOD
interface PaymentRequest { }          (API request)
interface PaymentResponse { }         (API response)
interface CartItem { }                (domain model)
interface Product extends BaseEntity { }
type PaymentMethod = 'credit' | 'debit'
enum PaymentStatus { Pending, Success, Failed }

// ❌ BAD
interface IPayment { }                (frontend shouldn't use I prefix)
type PaymentDto { }                   (should be PaymentResponse)
interface CreatePayment { }           (should be CreatePaymentRequest)
```

**Status**: ⚠️ MOSTLY COMPLIANT (some inconsistencies)

---

### Function Naming

**Pattern**: `<verb><Noun> or <verb><Noun>Async`

**Examples**:

```typescript
// ✅ GOOD
const fetchPayments = async () => { }
const createPayment = async (req) => { }
const updateCartItem = (id, qty) => { }
const formatCurrency = (amount) => { }
const validateEmail = (email) => { }
const isValidPhone = (phone) => { }

// ❌ BAD
const getPayments = async () => { }          (should be fetch for async)
const payment = async () => { }              (vague, should be fetchPayment)
const format = (amount) => { }               (too generic)
const validate = (data) => { }               (should be validatePaymentData)
```

**Status**: ⚠️ MOSTLY COMPLIANT

---

### Directory Structure Naming

**Frontend Feature Folder**:

```
features/
├── Cart/
│   ├── components/
│   │   ├── CartList.vue
│   │   ├── CartSummary.vue
│   │   └── CartEmpty.vue
│   ├── composables/
│   │   ├── useCart.ts
│   │   └── useCartItems.ts
│   ├── types/
│   │   ├── cart.ts
│   │   └── cartItem.ts
│   ├── utils/
│   │   ├── calculateTotal.ts
│   │   └── formatCartPrice.ts
│   ├── pages/
│   │   └── index.vue
│   └── README.md
```

**Naming Rules**:
- Feature folder: `PascalCase` (Cart, Product, Auth)
- Sub-folders: `lowercase` (components, composables, types, utils, pages)
- Files inside: `camelCase` or `PascalCase` (based on type)

**Status**: ❌ NOT IMPLEMENTED (needs creation)

---

### Enum Naming

**Pattern**: `<Domain><Qualifier>`

**Examples**:

```typescript
// ✅ GOOD
enum PaymentStatus {
  Pending = 'pending',
  Processing = 'processing',
  Succeeded = 'succeeded',
  Failed = 'failed',
}

enum PaymentMethod {
  CreditCard = 'credit_card',
  Debit = 'debit',
  OnlineGateway = 'online_gateway',
}

// ❌ BAD
enum Status {              (too generic)
enum PaymentStatuses {     (pluralized)
const PaymentStatus = {    (not an enum)
```

**Status**: ✅ MOSTLY COMPLIANT

---

## Configuration Naming

### Environment Variables

**Pattern**: `<COMPONENT>_<SETTING>`

**Examples**:

```bash
# Service URLs
SEPIDAR_BASE_URL=https://...
OTP_SERVICE_BASE_URL=http://...

# Credentials
POSTGRES_USER=...
POSTGRES_PASSWORD=...
JWT_SECRET=...

# Application Settings
ASPNETCORE_URLS=http://...
ASPNETCORE_ENVIRONMENT=Production

# Feature Flags
ENABLE_PAYMENT_VERIFICATION=true
DEBUG_MODE=false
```

**Rules**:
- All uppercase
- Single underscores between words
- No dots or dashes
- Prefixed by component (POSTGRES_, JWT_, etc.)

**Status**: ✅ COMPLIANT

---

### Configuration Files

**Pattern**: `appsettings.<environment>.json`

**Examples**:

```
appsettings.json              (defaults)
appsettings.Development.json  (dev overrides)
appsettings.Production.json   (prod overrides)
appsettings.Testing.json      (test overrides)
```

**Status**: ✅ MOSTLY COMPLIANT (some services missing env-specific files)

---

## Linting Configuration

### ESLint (Frontend)

**Recommended Config**:

```javascript
// eslintrc.json
{
  "extends": [
    "eslint:recommended",
    "plugin:vue/vue3-recommended",
    "plugin:@typescript-eslint/recommended"
  ],
  "rules": {
    "vue/multi-word-component-names": "off",
    "vue/no-multiple-template-root": "off",
    "@typescript-eslint/no-explicit-any": "warn",
    "camelcase": ["warn", { "properties": "never" }],
    "no-console": ["warn", { "allow": ["warn", "error"] }]
  }
}
```

**Status**: ⚠️ NOT ENFORCED (needs setup)

---

### C# StyleCop (Backend)

**Recommended Rules**:

```xml
<!-- .editorconfig -->
[*.cs]
# Naming conventions
dotnet_naming_rule.interfaces_should_be_begins_with_i.severity = suggestion
dotnet_naming_rule.types_should_be_pascal_case.severity = suggestion
dotnet_naming_rule.methods_should_be_pascal_case.severity = suggestion
dotnet_naming_rule.properties_should_be_pascal_case.severity = suggestion
dotnet_naming_rule.public_fields_should_be_pascal_case.severity = suggestion
dotnet_naming_rule.private_fields_should_be_camel_case_with_leading_underscore.severity = suggestion
```

**Status**: ⚠️ PARTIALLY ENFORCED (needs refinement)

---

## Checklist for Code Reviews

### Backend Review

- [ ] All classes follow naming convention (PascalCase)
- [ ] All methods follow naming convention (PascalCase)
- [ ] All properties follow naming convention (PascalCase)
- [ ] All private fields have underscore prefix
- [ ] All constants are UPPER_SNAKE_CASE
- [ ] All DTOs follow Request/Response/Dto pattern
- [ ] All exceptions inherit from ServiceException
- [ ] All interfaces start with I prefix
- [ ] No fully-qualified namespaces (use using)
- [ ] No commented code
- [ ] No magic numbers or strings (use constants)
- [ ] No secrets in code (use .env)
- [ ] Folder structure follows CQRS pattern
- [ ] Namespace matches folder structure
- [ ] No dead code

### Frontend Review

- [ ] All components are PascalCase.vue
- [ ] All composables start with `use`
- [ ] All types organized in `/types` folder
- [ ] All utils organized in `/utils` folder
- [ ] All async functions labeled with `Async` suffix
- [ ] All boolean functions start with `is` or `has`
- [ ] No hard-coded strings (use constants/i18n)
- [ ] No secrets in code (use .env)
- [ ] Consistent file naming within feature
- [ ] No commented code
- [ ] TypeScript strict mode enabled
- [ ] No `any` types without comment
- [ ] Proper error handling
- [ ] API calls use typed responses

---

## Summary

### Backend: ✅ 85% Compliant
- Strong naming conventions
- Good CQRS structure
- Minor: DTO naming inconsistency
- Minor: Some portfolio inconsistencies

### Frontend: ⚠️ 50% Compliant
- Good component naming
- Good composable naming
- **Missing**: Atomic Design structure
- **Missing**: Feature folder organization
- **Missing**: Centralized types/utils
- **Missing**: Store structure (Pinia)

### Overall: 🟡 **70% Compliant**

**Recommendation**: Enforce linting rules + implement frontend restructuring per REFACTORING_ROADMAP.md

## Purpose
This document exists to provide actionable, up-to-date guidance for this component.

## Scope
This document covers operational usage, maintenance expectations, and integration boundaries.

## Prerequisites
- Required runtime dependencies are installed.
- Required environment values are configured.
- Required access permissions are available.

## Configuration
- Keep runtime-sensitive values in real/main environment files.
- Keep version values synchronized between project version source and main environment.

## Run / Usage
- Follow the commands and workflows already documented in this file.
- Use repository scripts where available.

## Validation / Verification
- Validate behavior with existing test/health-check commands.
- Validate docs quality with: `scripts/docs/audit.sh`.

## Troubleshooting
- Check service logs and recent config/version changes.
- Re-verify main environment values before rollback decisions.

## Change Log
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
