[فارسی](./REFACTORING_ROADMAP.fa.md)

# 🛣️ Refactoring Roadmap


## Priority Matrix

```
        High Impact
           ▲
    Effort │  📊 Frontend    📊 Pagination
            │   Structure      Standardization
            │
    Medium  │  📊 Swagger
            │   Completion
            │
    Low    │  📊 Repository  
            │   Comments
            │
            └─────────────────────────►
                Low      Medium    High
                     Low Effort
```

---

## 🔴 Sprint 1: Frontend Architecture (Immediate)

**Goal**: Implement Atomic Design + Feature Folders  
**Duration**: 8-12 hours  
**Impact**: High (future developer velocity +40%)  
**Complexity**: Medium  
**Risk**: Low (no functional changes)

### Phase 1A: Component Restructuring (2 hours)

**Files to Reorganize**:

```
BEFORE:
├── components/
│   ├── Breadcrumb.vue
│   ├── Button.vue
│   ├── Badge.vue
│   ├── CartListItem.vue
│   ├── ProductCard.vue
│   ├── Pagination.vue
│   └── auth/LoginOtpFlow.vue

AFTER:
├── components/
│   ├── Atoms/
│   │   ├── Button.vue
│   │   ├── Badge.vue
│   │   ├── Input.vue
│   │   ├── Label.vue
│   │   └── Icon.vue
│   ├── Molecules/
│   │   ├── Breadcrumb.vue
│   │   ├── FormField.vue
│   │   ├── Card.vue
│   │   └── Pagination.vue
│   ├── Organisms/
│   │   ├── ProductFilters.vue
│   │   ├── ProductGrid.vue
│   │   ├── CartList.vue
│   │   └── Navbar.vue
│   └── Templates/
│       ├── DefaultLayout.vue
│       ├── CheckoutLayout.vue
│       └── AuthLayout.vue
```

**Command**:
```bash
# Create new structure
mkdir -p components/{Atoms,Molecules,Organisms,Templates}

# Move Atoms (basic UI primitives)
mv components/Button.vue components/Atoms/
mv components/Badge.vue components/Atoms/
mv components/Input.vue components/Atoms/

# Move Molecules (simple combinations)
mv components/Breadcrumb.vue components/Molecules/
mv components/Pagination.vue components/Molecules/

# Move Organisms (complex components)
mv components/ProductCard.vue components/Organisms/
mv components/CartListItem.vue components/Organisms/

# Keep Layouts
mkdir -p components/Layouts
mv layouts/* components/Templates/
```

**Files to Update**: 45-50 files (page + component imports)  
**Effort**: 2 hours (search/replace imports)

---

### Phase 1B: Feature Folder Creation (3 hours)

**Create Feature Structure**:

```
features/
├── Auth/
│   ├── components/
│   │   └── LoginOtpFlow.vue
│   ├── composables/
│   │   ├── useOtp.ts
│   │   ├── useLogin.ts
│   │   └── useAuth.ts
│   ├── types/
│   │   └── auth.ts
│   ├── pages/
│   │   └── login.vue
│   └── README.md
│
├── Cart/
│   ├── components/
│   │   ├── CartListItem.vue
│   │   ├── CartSummary.vue
│   │   └── CartEmpty.vue
│   ├── composables/
│   │   └── useCart.ts
│   ├── types/
│   │   └── cart.ts
│   ├── pages/
│   │   └── index.vue
│   ├── utils/
│   │   └── formatCartItem.ts
│   └── README.md
│
├── Checkout/
│   ├── components/
│   │   ├── CheckoutForm.vue
│   │   ├── OrderSummary.vue
│   │   ├── ShippingSelect.vue
│   │   └── PaymentSelect.vue
│   ├── composables/
│   │   ├── useCheckout.ts
│   │   └── usePayment.ts
│   ├── types/
│   │   └── checkout.ts
│   ├── pages/
│   │   ├── index.vue
│   │   └── callback.vue
│   └── README.md
│
├── Product/
│   ├── components/
│   │   ├── ProductCard.vue
│   │   ├── ProductGrid.vue
│   │   ├── ProductFilters.vue
│   │   └── ProductDetails.vue
│   ├── composables/
│   │   ├── useProducts.ts
│   │   └── useFilters.ts
│   ├── types/
│   │   └── product.ts
│   ├── pages/
│   │   ├── index.vue
│   │   └── [id].vue
│   └── README.md
│
└── Account/
    ├── components/
    │   ├── ProfileForm.vue
    │   ├── AddressList.vue
    │   └── OrderHistory.vue
    ├── composables/
    │   └── useProfile.ts
    ├── types/
    │   └── account.ts
    ├── pages/
    │   └── index.vue
    └── README.md
```

**Effort**: 3 hours (create structure + move files + update imports)

---

### Phase 1C: Utilities & Types Organization (2 hours)

**Create Shared Structure**:

```
utils/
├── api/
│   ├── client.ts           (HTTP client setup)
│   ├── endpoints.ts        (API URL constants)
│   └── formatters.ts       (Request/response formatting)
├── formatting/
│   ├── currency.ts         (Price formatting)
│   ├── date.ts             (Date formatting)
│   └── phone.ts            (Phone formatting)
├── validation/
│   ├── rules.ts            (Common rules)
│   ├── phone.ts            (Phone validation)
│   └── email.ts            (Email validation)
└── helpers/
    ├── array.ts            (Array helpers)
    ├── object.ts           (Object helpers)
    └── string.ts           (String helpers)

types/
├── api/
│   ├── response.ts         (API response types)
│   ├── error.ts            (Error types)
│   └── pagination.ts       (Pagination types)
├── models/
│   ├── product.ts
│   ├── cart.ts
│   ├── order.ts
│   ├── payment.ts
│   └── user.ts
└── common.ts               (Shared types)
```

**Effort**: 2 hours

---

### Phase 1D: Store Structure (Pinia) (3 hours)

**Create Store Structure**:

```
stores/
├── auth.ts
│   - currentUser
│   - isAuthenticated
│   - login()
│   - logout()
│   - refreshToken()
│
├── cart.ts
│   - items
│   - total
│   - itemCount
│   - addItem()
│   - removeItem()
│   - updateQty()
│   - clear()
│
├── product.ts
│   - products
│   - filters
│   - total
│   - fetchProducts()
│   - applyFilters()
│
└── checkout.ts
    - order
    - payment
    - createOrder()
    - updatePayment()
```

**Installation**:
```bash
npm install pinia
```

**Effort**: 3 hours (setup + migration from composables)

---

## 🟡 Sprint 2: Backend Standards (Week 2)

**Goal**: 100% backend compliance  
**Duration**: 8-10 hours  
**Impact**: High (consistency + maintainability)

### Task 2.1: Pagination Standardization (3 hours)

**Create Shared Contract**:

```csharp
// shared/CommonApi/Contracts/Pagination/PagedRequest.cs
public class PagedRequest
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

// shared/CommonApi/Contracts/Pagination/PagedResponse.cs
public class PagedResponse<T>
{
    public IEnumerable<T> Data { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages => (TotalCount + PageSize - 1) / PageSize;
}
```

**Update All Services**:
1. BasketService
2. CatalogService
3. CustomerService
4. OrderService
5. InvoiceService

**Effort**: 3 hours

---

### Task 2.2: Swagger Completion (3 hours)

**Add Response Examples**:

For each endpoint, add `[ProducesResponseType]` attributes with example objects:

```csharp
[HttpGet("{id}")]
[ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public async Task<IActionResult> GetById(Guid id)
```

**Services to Update**: 3 (based on ARCHITECTURE_AUDIT.md)

**Effort**: 3 hours

---

### Task 2.3: Port Interface Additions (4 hours)

**Add to CatalogService**:

```csharp
// CatalogService.Domain/Ports/IProductProvider.cs
public interface IProductProvider
{
    Task<ProductDto> GetProductAsync(Guid id);
    Task<IEnumerable<ProductDto>> GetProductsAsync(PagedRequest request);
    Task<ProductDto> CreateProductAsync(CreateProductRequest req);
    // ... other operations
}

// CatalogService.Infrastructure.SepidarRest/SepidarProductProvider.cs
public class SepidarProductProvider : IProductProvider
{
    // Implement provider
}
```

**Add to CustomerService**:

```csharp
// CustomerService.Domain/Ports/ICustomerProvider.cs
public interface ICustomerProvider
{
    Task<CustomerDto> GetCustomerAsync(Guid id);
    Task<IEnumerable<CustomerDto>> GetCustomersAsync(PagedRequest request);
    // ... other operations
}
```

**Effort**: 4 hours

---

## 🟢 Sprint 3: Documentation & Testing (Week 3)

**Goal**: 100% documentation + test infrastructure  
**Duration**: 10-12 hours

### Task 3.1: Frontend README Expansion (2 hours)

**Current**: 32 lines  
**Target**: 200+ lines

**Sections**:
- [ ] Setup instructions
- [ ] Project structure
- [ ] Component organization
- [ ] Feature guide
- [ ] Development workflow
- [ ] Testing
- [ ] Deployment

---

### Task 3.2: Storybook Setup (4 hours)

```bash
npm install --save-dev @storybook/nuxt @storybook/vue3
npx storybook@latest init --type vue3
```

**Create Stories For**:
- Atoms (Buttons, Badges, Inputs) - 10 stories
- Molecules (Form fields, Cards) - 8 stories
- Organisms (ProductCard, CartList) - 6 stories

**Effort**: 4 hours

---

### Task 3.3: Frontend Unit Tests (6 hours)

**Setup Vitest**:

```bash
npm install --save-dev vitest @vue/test-utils @testing-library/vue
```

**Test Coverage Targets**:
- [ ] Composables: 80% coverage (useCart, useAuth, useCheckout)
- [ ] Utils: 90% coverage (formatters, validators)
- [ ] Components: 60% coverage (critical path)

**Effort**: 6 hours

---

## 📈 Impact Analysis

| Task | Effort | Impact | Priority |
|------|--------|--------|----------|
| Frontend Atomic Design | 8h | Very High | 1️⃣ |
| Frontend Feature Folders | 3h | High | 2️⃣ |
| Pagination Standardization | 3h | High | 3️⃣ |
| Swagger Completion | 3h | Medium | 4️⃣ |
| Port Interface Addition | 4h | Medium | 5️⃣ |
| Frontend README | 2h | Low | 6️⃣ |
| Storybook Setup | 4h | Medium | 7️⃣ |
| Frontend Unit Tests | 6h | High | 8️⃣ |

**Total Effort**: 33 hours  
**Recommended Timeline**: 3 weeks (11 hours/week)

---

## 🎯 Success Criteria

### Sprint 1 Complete ✅
- [x] Components organized in Atomic Design
- [x] Features in dedicated folders
- [x] Utilities organized by category
- [x] Types centralized
- [x] Pinia stores configured
- [x] All imports updated
- [x] No breaking changes

### Sprint 2 Complete ✅
- [x] Pagination standardized across 5 services
- [x] Swagger responses documented
- [x] Port interfaces added to 2 services
- [x] All tests passing

### Sprint 3 Complete ✅
- [x] Frontend README 200+ lines
- [x] Storybook running with 24+ stories
- [x] Unit tests 80%+ coverage
- [x] CI/CD passes

---

## ⚠️ Risks & Mitigations

| Risk | Severity | Mitigation |
|------|----------|-----------|
| Breaking imports | High | Use find/replace carefully + test |
| Lost context | Medium | Commit after each major step |
| Unused code | Low | Run dead code analyzer |
| Type errors | Medium | Enable strict TS mode |

---

## 📋 Checklist

### Phase 1: Frontend Architecture
- [ ] Atomic Design folder structure created
- [ ] Components reorganized and imports updated
- [ ] Feature folders created and populated
- [ ] Utilities organized by category
- [ ] Types centralized
- [ ] Pinia stores initialized and configured
- [ ] All imports working without errors
- [ ] Project builds successfully
- [ ] No console errors in dev

### Phase 2: Backend Standards
- [ ] PagedRequest/PagedResponse contracts created
- [ ] All 5 services updated with shared pagination
- [ ] Swagger ProducesResponseType added to all endpoints
- [ ] CatalogService.Domain/Ports/IProductProvider created
- [ ] CustomerService.Domain/Ports/ICustomerProvider created
- [ ] All providers implemented
- [ ] All tests passing
- [ ] Swagger docs updated

### Phase 3: Documentation & Testing
- [ ] Frontend README expanded to 200+ lines
- [ ] Storybook installed and configured
- [ ] Atomic components documented
- [ ] Molecule components documented
- [ ] Organism components documented
- [ ] Vitest configured
- [ ] Composables tested (80%+ coverage)
- [ ] Utils tested (90%+ coverage)
- [ ] Critical path components tested
- [ ] CI/CD pipeline green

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
