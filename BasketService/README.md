[فارسی](./README.fa.md)

# Basket Service


The Basket Service owns the mutable shopping basket (cart) for the current user.

## Core Concepts

- **Internal Order vs. ERP Order**
  - The internal `Order` aggregate is created from the basket at checkout and is stored only in the `OrderService` database. It has no direct dependency on Sepidar and is the source of truth for the site's own order history.
  - ERP `Order`/`Quotation` (Sepidar) is created *after* checkout based on this internal Order and only when business rules require a Sepidar document (e.g., after choosing "pay in store" or after a successful online payment). Its identifiers (like `OrderRef`, `QuotationRef`) are stored only as provider references and are never exposed in public APIs.

## Core Responsibilities

- Manage the basket of the currently authenticated user (`/v1/api/Me/Basket`)
- Add/update/remove items in the basket
- Capture delivery address, delivery method, and payment method choices before checkout
- Expose basket totals (price, discount, tax, shipping, currency, guest flag) via `BasketDto`
- Never talk directly to Sepidar; all product/price/stock checks go through `CatalogService`
- Validate stock, price, address ownership, and basket limits at checkout

---

## Implemented Features & Capabilities

### ✅ Basket Management
- ✅ **Add Item to Basket** (`POST /v1/api/Me/Basket/Items`)
  - Fetch product info from CatalogService
  - Calculate price and tax based on TaxRate
  - Extract product image (ImageUrl) from Media
  - Store product snapshot (ProductSnapshot)
  - Check maximum allowed quantity (MaxQuantity)
  - **Set-Quantity semantics** for similar items (ItemId, SaleTypeId, UnitId):
    - `Quantity > 0` sets the final quantity (not additive)
    - `Quantity = 0` removes the item

- ✅ **Update Basket Item** (`PUT /v1/api/Me/Basket/Items/{id}`)
  - Change quantity
  - Enforce MaxQuantity limit
  - Recalculate prices

- ✅ **Remove Item from Basket** (`DELETE /v1/api/Me/Basket/Items/{id}`)
  - Remove item and recalculate basket totals

- ✅ **Clear Basket** (`DELETE /v1/api/Me/Basket`)
  - Remove all items

- ✅ **View Current Basket** (`GET /v1/api/Me/Basket`)
  - Display all items with full details
  - Auto-calculate TotalPrice, DiscountAmount, TaxAmount, ShippingCost

### ✅ Pricing & Calculations
- ✅ **Total Price Calculation** - Sum of all item NetPrice
- ✅ **Discount Calculation** - Based on item DiscountPercent (currently null)
- ✅ **Tax Calculation** - Based on TaxRate from CatalogService
- ✅ **Shipping Cost** - Currently zero (future: based on DeliveryMethod)
- ✅ **Multi-Currency Support** - Currency field (default: IRR)

### ✅ Validation & Business Rules
- ✅ **Stock Check** - CheckAvailability from CatalogService at Checkout
- ✅ **Max Quantity** - Enforce MaxQuantity (not yet received from CatalogService)
- ✅ **Basket Limits**
  - Max items: configured via `BasketLimits:MaxItems` (current default in `appsettings.json`: 2000)
  - Max total price: 10,000,000,000 IRR (1,000,000,000 Toman)
  - Centralized runtime rule: these non-sensitive limits belong in Consul under `basket-limits/max-items` and `basket-limits/max-total-price`; they should not be carried in `.env` or Vault.
- ✅ **Prevent Guest Checkout** - IsGuest must be false

### ⚡ Performance (Cache)
To reduce perceived slowness in Add/Merge/Sync (especially during rapid clicks or large merges), BasketService can cache Catalog results with short TTLs:
- `GetProductAsync` cached for a few minutes
- `ResolvePricesAsync` cached briefly (e.g., 30s) + short negative-cache for misses
- `CheckAvailabilityAsync` cached very briefly (e.g., 2s)

Configuration:
- `CatalogCache:*` in `BasketService/BasketService.Api/appsettings.json`
- Cache provider (optional):
  - Default: `Memory`
  - Redis: set `Cache:DefaultProvider=Redis` and configure `Cache:Providers:Redis` or env vars `REDIS_HOST/REDIS_PORT/REDIS_USERNAME/REDIS_PASSWORD`

### ✅ Address, Delivery & Payment
- ✅ **Set Delivery Address** (`PUT /v1/api/Me/Basket/Address`)
  - Validate address ownership via CustomerService
- ✅ **Set Delivery Method** (`PUT /v1/api/Me/Basket/DeliveryMethod`)
  - Store DeliveryMethodId
- ✅ **Set Payment Method** (`PUT /v1/api/Me/Basket/PaymentMethod`)
  - Store PaymentMethod (pay in store, cash on delivery)
- ✅ **Deterministic lock conflict on parallel mutation**
  - If another mutation (e.g., checkout) is holding the per-user basket lock, set-address/set-delivery/set-payment returns `409` with code `BasketMutationInProgress` (instead of unhandled `500`).
- ✅ **Stale checkout lock recovery**
  - A lock older than five minutes is atomically released by the next checkout or basket write. A fresh lock returns `409 BasketMutationInProgress` and its timestamp is not refreshed by unrelated writes.

### ✅ Checkout & Order Creation
- ✅ **Checkout** (`POST /v1/api/Me/Basket/Checkout`)
  - Verify basket is active
  - Verify basket is not empty
  - Validate address, delivery method, payment method
  - Resolve CustomerId via CustomerService (phone claim) before order creation
  - **🆕 Qty & Price Sync**: bulk validation from CatalogService (CheckoutValidate)
  - Resolve CurrencyId via CatalogService ResolvePrices (single SaleTypeId required)
  - Use StockId from CheckoutValidate (default active stock) for OrderService items
  - Check stock + sync prices and tax before order creation
  - Lock basket (Status: Locked)
  - Create order in OrderService
  - Mark as CheckedOut
  - Create new basket for user (basket cleanup)
  - Rollback on failure

### ✅ Guest Basket
- ✅ **Merge Guest Basket** (`POST /v1/api/Me/Basket/Merge`)
  - Merge guest basket with user basket after login
  - Validate all guest items
  - Check stock and price
  - **Idempotent merge policy** (retry-safe): for duplicate items, quantity becomes `max(serverQty, guestQty)`
  - Complete operation logging
  - Multi-device support (server-side)
- ✅ **🆕 Guest Basket Expiration**
  - Auto-expire guest baskets (default: 7 days)
  - Config: `BasketExpiration:GuestBasketDaysValid`
  - Status: `Expired` (soft delete)
  - Check in GetCurrentBasket + create new if expired

### ✅ Delivery Methods
- ✅ **Enum + Metadata in appsettings** - Configuration-driven storage
- ✅ **IDeliveryMethodProvider** - Interface for abstraction
- ✅ **LocalDeliveryMethodProvider** - Read from appsettings.json
- ✅ **Metadata**: PayInStore, CodPost (both BaseCost=0)
- ✅ **Ready for extension**: RemoteDeliveryMethodProvider for future DeliveryService
- ✅ **No redeploy**: Change metadata via environment variables or K8s ConfigMap

### ✅ State Management
- ✅ **Basket States**: Active, Locked, CheckedOut, **🆕 Expired**, Cancelled
- ✅ **Timestamps**: CreatedAt, UpdatedAt

### ✅ Security & Protection
- ✅ **Authentication** - JWT from IdentityService
- ✅ **Basket Ownership** - Users see only their own basket
- ✅ **Address Ownership** - Validated via CustomerService

### ✅ Integrations
- ✅ **CatalogService** - GetProduct, ResolvePrices, CheckAvailability, **🆕 CheckoutValidate (StockId)**
- ✅ **OrderService** - CreateOrder
- ✅ **CustomerService** - ValidateAddressOwnership

---

## End-to-end Cart Flow (Graph)

This diagram describes the **recommended** flow for `nik-plus` (Nuxt 3) + Gateway + BasketService.

Key rules:
- Basket item identity is **composite**: `(ItemId, SaleTypeId, UnitId)`.
- Mutations use **Set Quantity** semantics (not additive):
  - `POST /Me/Basket/Items` sets final quantity for the composite key.
  - `Quantity = 0` removes the item (if it exists).
- `POST /Me/Basket/Merge` is used **only once after login** (guest → user); background sync must use mutations, not merge.
- Merge policy is idempotent: `finalQty = max(serverQty, guestQty)` for duplicates.
- If basket requests return `401`, the client should attempt refresh; if refresh fails, the cart deauths to guest mode (items remain but server-only identifiers are cleared).

```mermaid
flowchart TD
  %% =========================
  %% Client / Nuxt
  %% =========================
  subgraph Browser["Browser (nik-plus UI)"]
    UI["Product Card / Product Detail / Cart Page"]
    CartStore["useCart(): local persisted state"]
    Pending["pending ops (coalesced per item key)"]
    Auth["useAuth(): access/refresh tokens"]
    UX["Cart skeleton + per-item pending UI"]
  end

  subgraph Nuxt["Nuxt Server (/server/api/*)"]
    ApiBasket["/api/basket/* proxies"]
    ApiAuth["/api/auth/* proxies"]
  end

  subgraph Identity["IdentityService"]
    IdApi["/v1/api/Identity/*"]
  end

  subgraph Gateway["API Gateway (5280)"]
    GW["/v1/api/Me/Basket/*"]
  end

  %% =========================
  %% BasketService
  %% =========================
  subgraph BasketSvc["BasketService"]
    MeCtrl["MeController (Me/Basket)"]
    App["Application Handlers"]
    Repo["Postgres (basketdb)"]
  end

  subgraph Catalog["CatalogService"]
    CatalogApi["Validate/ResolvePrices/CheckoutValidate"]
  end

  subgraph Customer["CustomerService"]
    CustomerApi["Validate Address Ownership"]
  end

  subgraph Order["OrderService"]
    OrderApi["Create Order"]
  end

  UI --> CartStore --> Pending

  %% Guest flow
  Pending -->|"guest: add/inc/dec/remove\n(local only)"| CartStore

  %% Auth flow
  UI -->|"OTP login / refresh"| Auth --> ApiAuth --> IdApi

  %% Logged-in mutations (Set Quantity)
  UI -->|"add / +/- / remove"| Pending
  Pending -->|"POST/PUT/DELETE /api/basket/items* (Set Quantity)"| ApiBasket --> GW --> MeCtrl --> App
  App -->|"validate product + resolve prices\n(affected items only)"| CatalogApi
  App -->|"upsert by (ItemId,SaleTypeId,UnitId)\nqty==0 => remove"| Repo
  App --> MeCtrl --> GW --> ApiBasket --> CartStore

  %% 401 expiry behavior
  ApiBasket -->|"401 Unauthorized"| Auth
  Auth -->|"refresh ok"| ApiAuth
  Auth -->|"refresh failed => deauth to guest\n(clear server IDs)"| CartStore

  %% Login + one-time merge
  Auth -->|"login success"| Pending
  Pending -->|"POST /api/basket/merge-guest (one-time)"| ApiBasket --> GW --> MeCtrl --> App
  App -->|"merge policy: finalQty = max(serverQty, guestQty)"| Repo
  App -->|"resolve product + price only when needed"| CatalogApi

  %% Read/sync
  UX -->|"cart page: show skeleton while syncing"| CartStore
  CartStore -->|"GET /api/basket (force sync on cart page)"| ApiBasket

  %% Checkout
  UI -->|"POST /api/basket/checkout"| ApiBasket --> GW --> MeCtrl --> App
  App -->|"CheckoutValidate (bulk qty/price/stock + StockId)"| CatalogApi
  App -->|"validate selected address"| CustomerApi
  App -->|"create order"| OrderApi
  App -->|"lock + checkout basket + cleanup"| Repo
```

### Retry & Idempotency Notes
- For logged-in users, the client should be able to retry mutations safely:
  - Prefer setting the desired final `Quantity` (Set Quantity).
  - Avoid calling merge for background retries.
- For merge retries:
  - Because merge uses `max(serverQty, guestQty)`, retries do not inflate quantities.

### Performance Notes
- Merge skips Catalog/price calls when the server already has `Quantity >= guestQuantity` for the same composite key.

## ⚠️ INACTIVE Features (Ready but Disabled)

### 🔒 Coupon/Discount Codes
- 🔒 **ApplyCoupon** (`PUT /v1/api/Me/Basket/Coupon`) - **INACTIVE**
  - Full structure implemented but disabled
  - Requires CouponService to activate
  - Currently throws `NotImplementedFeatureException`
  - Also rejected during Checkout

**Why inactive?** CouponService is not yet implemented.

---

## 🚧 Future Features (Planned)

### 📋 Roadmap
1. **Coupon Service (CouponService)**
   - Validate coupon codes
   - Check expiry, usage limits, minimum purchase
   - Calculate discount based on coupon rules
   - Multiple coupon combination rules

2. **Advanced Shipping Cost Calculation**
   - Calculate based on distance (Google Maps API)
   - Calculate based on total weight & volume
   - Time slot selection
   - Carrier API integration (post/shipping)
   - Real-time tracking

3. **MaxQuantity & DiscountPercent from CatalogService**
   - Add MaxQuantity and DiscountPercent fields to ProductDto in CatalogService
   - Populate these fields in BasketItem

5. **Delivery/Payment Compatibility**
   - Check DeliveryMethod compatibility with PaymentMethod
   - Validate compatibility with address and products

6. **Abandoned Cart Tracking**
   - Track abandoned baskets
   - Send reminders for marketing

7. **Cache & Performance**
   - Implement CachedBasketRepository
   - Snapshot for faster recovery

8. **Basket History**
   - Track basket changes
   - Restore previous basket state

---

## Technical Stack

- **Tech**: ASP.NET Core 9, Postgres (basketdb), JWT Auth
- **Architecture**: Clean Architecture with CQRS
  - `BasketService.Api` - Controllers and Program.cs
  - `BasketService.Application` - Commands, Queries, Handlers, DTOs
  - `BasketService.Domain` - Entities, Ports (interfaces)
  - `BasketService.Infrastructure` - Repository, ExternalServices, DI
  - `BasketService.Infrastructure.Postgres` - DbContext, Migrations
- **Database Init**: DbInitializer ensures the database and schema exist on startup.

## Configuration

- **Non-sensitive**: `BasketService/BasketService.Api/appsettings.json` (Swagger and Jwt)
- **Environment**: `BasketService/BasketService.Api/.env`
  - `ASPNETCORE_URLS`
  - `POSTGRES_*` (optional)
  - `JWT_SECRET`
  - `BASKET_APP_VERSION`
  - `CATALOG_BASE_URL`
  - `ORDER_BASE_URL`
  - `CUSTOMER_BASE_URL`

---

## Development Notes

1. **Enable Coupon**: First implement CouponService, then remove `throw new NotImplementedFeatureException` and replace with actual logic.
2. **Shipping Cost**: With DeliveryService implementation, add shipping cost calculation in SetDeliveryMethod.
3. **MaxQuantity**: Add field to CatalogService and populate in AddBasketItem.
4. **Guest Merge**: Implement merge logic in client or with dedicated endpoint.
5. **Mutation Durability**: Add/Merge must return success only after durable DB persistence is verified; otherwise return `409` (`BasketPersistenceConflict` / `BasketMergePersistenceConflict`).

---

## API Endpoints

### Current User (Me)
- `GET /v1/api/Me/Basket` - View basket
- `POST /v1/api/Me/Basket/Items` - Add item
- `PUT /v1/api/Me/Basket/Items/{id}` - Update item
- `DELETE /v1/api/Me/Basket/Items/{id}` - Remove item
- `DELETE /v1/api/Me/Basket` - Clear basket
- `PUT /v1/api/Me/Basket/Address` - Set address
- `PUT /v1/api/Me/Basket/DeliveryMethod` - Set delivery method
- `PUT /v1/api/Me/Basket/PaymentMethod` - Set payment method
- `PUT /v1/api/Me/Basket/Coupon` - Apply coupon (**INACTIVE**)
- `POST /v1/api/Me/Basket/Checkout` - Checkout
- `POST /v1/api/Me/Basket/Merge` - Merge guest basket

### Admin
- `GET /v1/api/Basket/{id}` - View specific basket
- `GET /v1/api/Basket/Paged` - Paginated basket list

## Purpose
This document provides operational and integration guidance for `BasketService`.

## Scope
- Service behavior overview
- Configuration and usage guidance
- Validation and troubleshooting references

## Prerequisites
- Required runtime dependencies are installed
- Required environment variables are configured
- Required service access is available

## Run / Usage
- Use the run commands and endpoint examples already documented in this file

## Validation / Verification
- Validate documented flows against the current implementation and `scripts/docs/audit.sh`

## Troubleshooting
- Check service logs, configuration values, and dependency connectivity first

## Change Log
- 2026-03-29: Standard sections added to align the README with repository documentation governance.

## Ownership
- BasketService team
