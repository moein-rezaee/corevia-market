[فارسی](./ARCHITECTURE_ISSUES.fa.md)



## 🚨 Issues Breakdown

### **Backend: 3 Issues** (Minor)

#### 1. ❌ Inconsistent Repository Pattern
- **Priority**: 🟡 Medium (4 hours to fix)
- **Impact**: Low - Working but inconsistent

**Example Problem**:
```csharp
// BasketService - Custom
public interface IBasketRepository { ... }

// OrderService - Maybe different
public interface IOrderRepository { ... }

// Should be unified:
public interface IRepository<T> { ... }
public interface IBasketRepository : IRepository<Basket> { ... }
```

---

#### 2. ❌ Missing Ports for External Services
- **File**: CatalogService, CustomerService
- **Priority**: 🟡 Medium (3 hours)
- **Impact**: Low - Works now, but provider switching hard

**Example Problem**:
```csharp
// Current - No abstraction
public class SepidarCatalogRepository : IRepository<Product> { }

// Should be:
public interface IProductProvider { }
public class SepidarProductProvider : IProductProvider { }
```

---

#### 3. ❌ No Shared Pagination Convention
- **Priority**: 🟡 Medium (2 hours)
- **Impact**: Low - Consistency issue

**Example Problem**:
```csharp
// BasketService
GetPaged(int pageNumber, int pageSize)

// OrderService (might be different)
GetOrders(int page, int size)

// Should be unified
GetPaged(PagedRequest request)
```

---

### **Frontend: 5 Issues** (Major)

#### 1. ❌ No Atomic Design Structure
- **File**: `/../corevia-nikplus-ui/components/`
- **Priority**: 🔴 HIGH (8 hours)
- **Impact**: High - Hard to find & reuse components

**Current Problem**:
```
components/
├── Breadcrumb.vue
├── CartListItem.vue
├── ProductCard.vue
├── auth/
└── ...
```

**Should Be**:
```
components/
├── Atoms/          (Button, Input, Badge)
├── Molecules/      (SearchBox, FormField, ProductCard)
├── Organisms/      (ProductList, CheckoutForm, Header)
└── Templates/      (ProductTemplate)
```

---

#### 2. ❌ No Feature Folder Structure
- **Problem**: Cart, Checkout, Product features scattered - no feature grouping
- **File**: `/../corevia-nikplus-ui/`
- **Priority**: 🔴 HIGH (6 hours)
- **Impact**: High - Hard to maintain features

**Should Be**:
```
features/
├── cart/
│   ├── components/
│   ├── composables/
│   ├── types/
│   └── pages/
├── checkout/
└── product/
```

---

#### 3. ❌ No Utilities Organization
- **Problem**: Utilities scattered in composables
- **File**: `/../corevia-nikplus-ui/composables/`
- **Priority**: 🟡 Medium (4 hours)
- **Impact**: Medium - Hard to find utilities

**Should Have**:
```
utils/
├── api/          (HTTP client, interceptors)
├── formatting/   (currency, date, persian numbers)
├── validation/   (phone, email, form)
└── helpers/      (array, object, string helpers)
```

---

#### 4. ❌ No Type Organization
- **Problem**: Types scattered in files
- **File**: `/../corevia-nikplus-ui/types/`
- **Priority**: 🟡 Medium (3 hours)
- **Impact**: Medium - Type imports messy

**Should Have**:
```
types/
├── api/          (API responses)
├── models/       (Domain models)
├── components/   (Component prop types)
└── common.ts     (Shared types)
```

---

#### 5. ❌ No Store Structure (Pinia)
- **Problem**: No state management structure
- **File**: `/../corevia-nikplus-ui/`
- **Priority**: 🟡 Medium (4 hours)
- **Impact**: Medium - Hard to manage global state

**Should Have**:
```
stores/
├── modules/
│   ├── auth.ts
│   ├── cart.ts
│   ├── user.ts
│   └── notifications.ts
└── composables/
```

---

### **Documentation: 1 Issue**

#### 1. ❌ Frontend README Incomplete
- **Problem**: Only 32 lines - missing architecture, setup, API integration
- **File**: `/../corevia-nikplus-ui/README.md`
- **Priority**: 🟡 Medium (2 hours)
- **Impact**: Low - Information scattered

#### 2. ❌ Missing ADR (Architecture Decision Records)
- **Problem**: No documentation of architectural decisions
- **Priority**: 🟡 Medium (3 hours)
- **Impact**: Low - Decision rationale unclear

#### 3. ⚠️ Swagger Incomplete in 3 Services
- **Problem**: Some services missing response examples
- **Priority**: 🟡 Medium (2 hours)
- **Impact**: Low - API understanding harder

---

### **Naming Conventions: 2 Issues**

#### 1. ⚠️ DTO/Request/Response Inconsistency
- **Problem**: Sometimes `Request`, sometimes `Dto`, sometimes `Response`
- **File**: Multiple services
- **Priority**: 🟡 Medium

**Standard Should Be**:
```csharp
CreateBasketRequest.cs    // Input to API
CreateBasketResponse.cs   // Output from API

OR consistently:
CreateBasketRequestDto.cs
GetBasketResponseDto.cs
```

#### 2. ⚠️ Routing Inconsistency
- **Problem**: `MeController` vs `/Me/BasketController`
- **File**: BasketService, etc
- **Priority**: 🟡 Low

---

## 📊 Total Issues

```
Backend:  3 issues (all minor, 9 hours total)
Frontend: 5 issues (all major, 25 hours total)
Docs:     3 issues (all medium, 7 hours total)
Naming:   2 issues (all medium, 3 hours total)
────────────────────────────────────────────
TOTAL: 13 issues | 44 hours refactoring
```

---

## 🎯 Fix Priority

### Immediate (This Week)
- [ ] Backend: Repository standardization (4h)
- [ ] Frontend: Atomic Design structure (8h)
- [ ] Frontend: Feature folders (6h)

### Next Week
- [ ] Backend: Port interfaces (4h)
- [ ] Frontend: Utilities organization (4h)
- [ ] Frontend: Types organization (3h)
- [ ] Frontend: Store structure (4h)
- [ ] Documentation: Frontend README (2h)

### Later (Nice to Have)
- [ ] ADR documentation (3h)
- [ ] Swagger completion (2h)
- [ ] DTO/Request/Response standardization (3h)
- [ ] Frontend testing (10h+)
- [ ] Storybook (6h+)

---

## ✅ Strengths (No Issues)

- ✅ **Clean Architecture**: Excellent - 4 layer separation
- ✅ **CQRS**: Excellent - Vertical slices perfect
- ✅ **Port/Adapter**: Excellent - PaymentService shows best practice
- ✅ **Security**: Excellent - Scope isolation, M2M auth
- ✅ **Logging**: Excellent - Consistent across services
- ✅ **Error Handling**: Excellent - Shared exceptions
- ✅ **Code Quality**: No dead code, no secrets, no magic numbers
- ✅ **Service Documentation**: 49 README files complete
- ✅ **Database Patterns**: Good repository usage
- ✅ **Dependency Injection**: Good configuration

---

## 📈 Overall Assessment

| Aspect | Status | Score |
|--------|--------|-------|
| Backend | ✅ Excellent | 8.5/10 |
| Frontend | ⚠️ Needs work | 6.5/10 |
| Documentation | ✅ Excellent | 9/10 |
| Security | ✅ Excellent | 9.5/10 |
| Code Quality | ✅ Good | 8/10 |
| Testing | ❌ Missing | 2/10 |
| **Overall** | 🟢 **Good** | **7.4/10** |

---

## 🚀 Recommendation

**✅ Ready to Deploy** - Backend/security/docs are solid

**But Need to Fix**:
1. Frontend structure refactoring (Atomic Design + Features)
2. Backend repository standardization
3. Frontend README expansion

**Timeline**: 
- Critical: 18-20 hours (this sprint)
- Important: 11-13 hours (next sprint)
- Optional: 15+ hours (future)

---

## 🔗 Full Reports

- [ARCHITECTURE_AUDIT.md](ARCHITECTURE_AUDIT.md) - Detailed audit
- [REMAINING_WORK.md](REMAINING_WORK.md) - Payment flow status
- [AGENTS.md](AGENTS.md) - Global rules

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
