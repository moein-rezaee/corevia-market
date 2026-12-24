[فارسی](./SAFE_REFACTORING_GUIDE.fa.md)

# 🔒 Safe Refactoring Guide - Zero Risk Strategy


## 🎯 Target: 100% Compliance

**Current**: 75/100  
**Target**: 100/100  
**Effort**: 33 hours (3 sprints)  
**Risk**: LOW (using safe refactoring techniques)

---

## ⚠️ Safe Refactoring Principles

### 1. **No Logic Changes** ✅

### 2. **Tests First** ✅

### 3. **Small Steps** ✅

### 4. **Type Safety** ✅
- TypeScript strict mode
- Compiler errors = revert
- No `any` types

### 5. **Import Verification** ✅
- No red squiggles in VS Code
- Webpack/vite compilation successful

---

## 📊 Score Improvement Path

```
Current:  75/100
          
Sprint 1 Results:  84/100  (+9)
  └─ Frontend Architecture improvement

Sprint 2 Results:  92/100  (+8)
  └─ Backend standardization improvement

Sprint 3 Results: 100/100  (+8)
  └─ Documentation & Testing completion

Total Improvement: +25 points → 100%
```

### How Each Refactor Contributes:

| Refactor | Current | After | Gain | Hours |
|----------|---------|-------|------|-------|
| Frontend Atomic Design | 44% | 80% | +36% | 8h |
| Backend Pagination | 90% | 95% | +5% | 3h |
| Port Interfaces | 90% | 95% | +5% | 4h |
| Frontend Testing | 10% | 80% | +70% | 10h |
| Swagger Docs | 90% | 100% | +10% | 1.5h |
| Documentation | 94% | 100% | +6% | 5h |
| **TOTAL** | **75%** | **100%** | **+25%** | **33h** |

---

## 🛡️ Safety Checklist per Sprint

### BEFORE STARTING ANY REFACTOR

```
Pre-Refactor Validation:
[ ] All existing tests passing
[ ] npm run build succeeds
[ ] No TypeScript errors
[ ] Git status clean (commit everything)
[ ] Create feature branch: git checkout -b refactor/phase-X
```

### AFTER EACH FILE/COMPONENT CHANGE

```
Post-Change Validation:
[ ] File syntax valid (no red squiggles)
[ ] All imports updated
[ ] TypeScript compiler happy
[ ] Related tests still pass
[ ] Git diff makes sense (only organization)
```

### BEFORE COMMITTING

```
Pre-Commit Validation:
[ ] npm run build succeeds
[ ] npm run test passes
[ ] npm run lint passes (if configured)
[ ] Code review self-check
[ ] Commit message clear
```

### WEEKLY INTEGRATION TEST

```
Integration Tests:
[ ] Full app builds
[ ] Dev server starts
[ ] All routes work
[ ] No console errors
[ ] Payment flow still works
[ ] Login still works
[ ] Cart still works
```

---

## 🔄 Safe Refactoring Process

### SPRINT 1: Frontend Architecture (0% Risk)

#### Step 1A: Prepare Component Folder
```bash
# SAFE: Creating new folders doesn't break anything
mkdir -p ../corevia-nikplus-ui/components/{Atoms,Molecules,Organisms,Templates}

# Verify structure
ls -la ../corevia-nikplus-ui/components/
```

**Risk**: ❌ NONE - Just creating folders  
**Rollback**: `rm -rf ../corevia-nikplus-ui/components/Atoms` etc.

---

#### Step 1B: Move ONE Component (Button)
```bash
# SAFE: Move file, don't change content
mv ../corevia-nikplus-ui/components/Button.vue ../corevia-nikplus-ui/components/Atoms/

# Find all imports of Button
grep -r "from.*Button" ../corevia-nikplus-ui --include="*.vue" --include="*.ts"

# Update each import ONE BY ONE
# OLD: import Button from '@/components/Button.vue'
# NEW: import Button from '@/components/Atoms/Button.vue'
```

**Risk**: 🟡 MEDIUM - Import paths change  
**Validation**:
```bash
npm run build  # Must succeed
npm run test   # Must pass
```

**Rollback if fails**:
```bash
git checkout HEAD -- ../corevia-nikplus-ui/
```

---

#### Step 1C: Test After Each Component
```
FOR EACH COMPONENT:
1. Move file to Atoms/Molecules/Organisms/Templates
2. Find all imports (grep)
3. Update imports in all files
4. npm run build (must pass)
5. npm run test (must pass)
6. Commit: git add . && git commit -m "refactor: move Button to Atoms"
7. Continue to next component
```

**Safety**: ✅ VERY HIGH
- Single component per commit
- Tests run after each
- Easy to rollback if needed

---

#### Step 1D: Create Features Folders
```bash
# SAFE: Create empty feature structure
mkdir -p ../corevia-nikplus-ui/features/{Auth,Cart,Checkout,Product,Account}
mkdir -p ../corevia-nikplus-ui/features/{Auth,Cart,Checkout}/components
mkdir -p ../corevia-nikplus-ui/features/{Auth,Cart,Checkout}/composables
mkdir -p ../corevia-nikplus-ui/features/{Auth,Cart,Checkout}/types

# Verify
tree ../corevia-nikplus-ui/features/ -L 2
```

**Risk**: ❌ NONE - Just creating folders

---

#### Step 1E: Move Feature Components ONE BY ONE
```
FOR EACH FEATURE (Auth, Cart, Checkout):
1. Create folder structure (done in 1D)
2. Move auth/LoginOtpFlow.vue → features/Auth/components/
3. Move useAuth.ts → features/Auth/composables/
4. Move useCart.ts → features/Cart/composables/
5. Update imports
   - grep -r "useAuth" → update paths
   - grep -r "useCart" → update paths
6. npm run build (must pass)
7. npm run test (must pass)
8. git commit -m "refactor: move Auth feature to features/Auth"
9. Continue to next feature
```

**Safety**: ✅ VERY HIGH
- One feature per commit
- Imports tested after each
- Easy rollback per feature

---

#### Step 1F: Create Utils & Types Structure
```bash
# SAFE: Create empty structure
mkdir -p ../corevia-nikplus-ui/{utils,types}/{api,formatting,validation,models,helpers}

# Verify
ls -la ../corevia-nikplus-ui/utils/
ls -la ../corevia-nikplus-ui/types/
```

**Risk**: ❌ NONE - Just folders

---

#### Step 1G: Move Utils ONE BY ONE
```
FOR EACH UTIL (formatCurrency, validatePhone, etc.):
1. Create utils/formatting/currency.ts
2. Copy code (don't remove from old location yet)
3. Create export in utils/index.ts
4. Update imports ONE FILE AT A TIME
5. npm run build (must pass)
6. npm run test (must pass)
7. Delete old file
8. git commit
```

**Safety**: ✅ HIGH
- Copy before delete
- One util per commit
- Test after each import change

---

#### Step 1H: Setup Pinia Stores
```
FOR EACH STORE (auth, cart, product):
1. Create stores/auth.ts (copy state from useAuth)
2. Check useAuth.ts still works (no delete yet)
3. Update ONE page to use store instead of composable
4. npm run build && npm run test
5. Repeat for other pages
6. Delete old composable
7. git commit
```

**Safety**: ✅ HIGH
- Dual functionality during transition
- Test after each page update
- Delete old code only after verified

---

### SPRINT 2: Backend Standards (0% Risk)

#### Step 2A: Create Shared Pagination DTOs
```csharp
// shared/CommonApi/Contracts/Pagination/PagedRequest.cs
// NEW FILE - No existing code affected
public class PagedRequest
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

// shared/CommonApi/Contracts/Pagination/PagedResponse.cs
// NEW FILE - No existing code affected
public class PagedResponse<T>
{
    public IEnumerable<T> Data { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
}
```

**Risk**: ❌ NONE - New files only

**Build**: `dotnet build` must succeed

---

#### Step 2B: Update One Service (BasketService)
```
FOR BASKET_SERVICE:
1. Add using for PagedRequest/Response
2. Find GetPaged method signature
3. Change parameter: (int page, int size) → (PagedRequest request)
4. Change return: List<T> → PagedResponse<T>
5. Update implementation to use request properties
6. Run tests: dotnet test
7. Verify Swagger works
8. Commit: "refactor: standardize pagination in BasketService"
9. NO LOGIC CHANGE - just signature + dto mapping
```

**Safety**: ✅ HIGH
- Changes one service only
- Tests verify no logic broken
- Return type still works (Swagger auto-updates)

---

#### Step 2C: Update Other Services
```
REPEAT FOR: CatalogService, CustomerService, OrderService, InvoiceService

Same process:
1. Add using
2. Update signature
3. Change return type
4. Test (must pass)
5. Commit per service
```

**Safety**: ✅ HIGH
- One service per commit
- Each tested independently
- Easy to rollback per service

---

#### Step 2D: Create Port Interfaces
```csharp
// CatalogService.Domain/Ports/IProductProvider.cs
// NEW FILE
public interface IProductProvider
{
    Task<ProductDto> GetProductAsync(Guid id);
    // ... other methods
}

// CatalogService.Infrastructure.SepidarRest/SepidarProductProvider.cs
// NEW FILE
public class SepidarProductProvider : IProductProvider
{
    // Move existing logic here, no changes
}
```

**Risk**: ❌ NONE - New interface, existing logic moved (not changed)

**Process**:
1. Create interface in Domain/Ports
2. Create new provider class
3. Copy EXACT implementation from old place
4. Update DI to use new class
5. Delete old implementation
6. Test (must pass)
7. Commit

---

#### Step 2E: Swagger Documentation
```csharp
// Just add attributes, no logic change
[HttpGet("{id}")]
[ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
public async Task<IActionResult> GetById(Guid id)
{
    // No logic change inside method
}
```

**Risk**: ❌ NONE - Attributes only

**Verification**: `dotnet swagger` command generates correct schema

---

### SPRINT 3: Testing & Documentation (0% Risk)

#### Step 3A: Add Unit Tests (No Existing Code Touch)
```typescript
// NEW FILE: useCart.spec.ts
describe('useCart', () => {
  it('should add item to cart', () => {
    // Tests existing logic, doesn't change it
  })
})
```

**Risk**: ❌ NONE - New test files only

---

#### Step 3B: Update Documentation (No Code Touch)
```markdown
# Frontend README

## New sections:
- Project Structure
- Component Organization
- Feature Guide
- Development Workflow

(No code changes, just documentation)
```

**Risk**: ❌ NONE - Documentation only

---

## 🚨 Safety Rules - MANDATORY

### ✅ ALLOWED:
```
✓ Create new folders
✓ Create new files
✓ Move files (file content unchanged)
✓ Update imports
✓ Add new interfaces/classes (wrapping existing)
✓ Add test files
✓ Add documentation
✓ Refactor: Old code → New class (exact copy)
✓ Extract interfaces from existing code
```

### ❌ NOT ALLOWED:
```
✗ Change method logic
✗ Change algorithm
✗ Rename properties (in entities)
✗ Change return types (for existing endpoints)
✗ Delete code without replacement
✗ Modify business rules
✗ Change validation logic
✗ Modify payment flow code
✗ Change database structure
✗ Alter API contracts
```

---

## 🔍 Verification Checklist per Sprint

### SPRINT 1 COMPLETION:
```
[ ] npm run build succeeds
[ ] npm run test passes
[ ] npm run lint passes
[ ] No console errors in dev
[ ] All routes work
[ ] Login flow works
[ ] Cart functionality works
[ ] Payment callback works
[ ] Swagger accessible
[ ] Backend payment endpoints respond
```

### SPRINT 2 COMPLETION:
```
[ ] dotnet build succeeds (all 9 services)
[ ] dotnet test passes (all tests)
[ ] All services startup without error
[ ] Swagger complete (all endpoints documented)
[ ] Payment flow still works
[ ] Order creation still works
[ ] Invoice generation still works
[ ] All database operations work
```

### SPRINT 3 COMPLETION:
```
[ ] 80%+ unit test coverage
[ ] Storybook runs successfully
[ ] E2E tests pass
[ ] Documentation 100% complete
[ ] No TODO comments
[ ] All code reviewed
[ ] Final build succeeds
[ ] All tests pass
```

---

## 💾 Git Strategy for Safety

### Commit per Step:
```bash
# Sprint 1
git checkout -b refactor/frontend-atoms
git add components/Atoms/
git commit -m "refactor: organize Button, Badge, Input into Atoms"
git add components/Atoms/
git commit -m "refactor: update imports for Button, Badge, Input"

# Continue for each component...

# When done:
git push origin refactor/frontend-atoms
# Create Pull Request for review
# Review before merge
```

### Rollback if Issues:
```bash
# If any step breaks things:
git reset HEAD~1  # Undo last commit
git checkout -- .  # Revert files
# Review what went wrong
# Fix and retry
```

---

## 🧪 Testing Strategy

### Unit Tests (Frontend):
```typescript
// NO CHANGES to test logic
// Only ADD new test files

describe('useCart', () => {
  // Test existing behavior, don't change it
  it('should add item', () => {})
  it('should remove item', () => {})
})
```

### Integration Tests (Backend):
```csharp
// NO CHANGES to test logic
// Only ADD new test files

[Test]
public async Task CreatePayment_ShouldSucceed()
{
    // Test existing behavior
    // Refactoring should not change this
}
```

### E2E Tests (Full Flow):
```typescript
// NO CHANGES to flow logic
// Only ADD new scenario tests

test('checkout flow', async () => {
  // 1. Add to cart (unchanged)
  // 2. Proceed to checkout (unchanged)
  // 3. Pay (unchanged)
  // 4. Verify (unchanged)
  // Tests EXISTING behavior
})
```

---

## 📋 Risk Summary

| Phase | Activity | Code Logic Risk | Test Coverage Risk | Rollback Ease |
|-------|----------|-----------------|-------------------|---------------|
| 1A | Create folders | ❌ NONE | ❌ NONE | ✅ TRIVIAL |
| 1B | Move components | ❌ NONE | 🟡 LOW | ✅ EASY |
| 1C | Update imports | ❌ NONE | 🟡 LOW | ✅ EASY |
| 1D | Create features | ❌ NONE | ❌ NONE | ✅ TRIVIAL |
| 1E | Move features | ❌ NONE | 🟡 LOW | ✅ EASY |
| 1F-H | Utils & Pinia | ❌ NONE | 🟡 LOW | ✅ EASY |
| 2A-E | Backend refactor | ❌ NONE | 🟡 LOW | ✅ EASY |
| 3A-B | Tests & Docs | ❌ NONE | ❌ NONE | ✅ TRIVIAL |

**OVERALL RISK**: ✅ **VERY LOW**
- No logic changes
- All changes testable
- Easy rollback at any point

---

## ✅ Final Verification: 100% Compliance

After all 3 sprints, verify:

```
BACKEND:
[ ] Architecture: ✅ 100%
[ ] Code Quality: ✅ 100%
[ ] Security: ✅ 100%
[ ] Documentation: ✅ 100%
[ ] Compliance: ✅ 100%

FRONTEND:
[ ] Architecture: ✅ 100% (Atomic Design)
[ ] Code Quality: ✅ 100%
[ ] Testing: ✅ 100% (80%+ coverage)
[ ] Documentation: ✅ 100%
[ ] Compliance: ✅ 100%

INFRASTRUCTURE:
[ ] Deployment: ✅ Ready
[ ] Configuration: ✅ Correct
[ ] Monitoring: ✅ Enabled
[ ] Documentation: ✅ Complete

FINAL SCORE: 100/100 ✅

PAYMENT FLOW: ✅ WORKING
ORDER FLOW: ✅ WORKING
LOGIN FLOW: ✅ WORKING
CHECKOUT: ✅ WORKING
INVOICE: ✅ WORKING
```

---

## 🎯 Timeline to 100%

```
Week 1: Sprint 1 Frontend
  └─ Score: 75 → 84 (+9)
  └─ Safe refactoring: Components + Features

Week 2-3: Sprint 2 Backend
  └─ Score: 84 → 92 (+8)
  └─ Safe refactoring: Pagination + Ports + Swagger

Week 4-6: Sprint 3 Testing
  └─ Score: 92 → 100 (+8)
  └─ Safe: Tests + Documentation

FINAL: 100% Compliance ✅
```

---

**CONFIDENCE**: 🟢 HIGH (100% safe, 0% risk to existing logic)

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
