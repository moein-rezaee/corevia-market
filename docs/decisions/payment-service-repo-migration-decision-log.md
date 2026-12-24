[فارسی](./payment-service-repo-migration-decision-log.fa.md)

# Payment Service Repo Migration and IranTarakonesh Provider Decisions

## Purpose
This is where architecture/product decisions made before and during the design of the [PaymentService Repo Migration and IranTarakonesh Provider Roadmap](../roadmaps/services/payment-service-repo-migration-roadmap.md) are recorded, so they are not lost inside the roadmap's prose and remain referenceable/reviewable.

## Scope
- Naming and identity of the new `corevia-payment` repo.
- Authentication and network model for the IranTarakonesh inbound callback.
- Depth of the Phase 7 end-to-end test.
- Security boundaries / out-of-scope items for this migration (returnUrl, early removal of the market source, where secrets are kept).

## Prerequisites
- The migration roadmap must be read before changing these decisions.
- A decision's outcome is only recorded after explicit user approval in this document.

## Configuration
- No secret, raw credential, or AccessKey/client_secret value is stored in this document.
- Evidence links must point to the roadmap, a spec, or a sourced reference document.

## Decision Backlog

### DEC-001 - New Payment repo naming
Status: Accepted

Options:
- Derive the regex rules from `service-repo.provision.values.schema.yaml` and match exactly the already-executed `catalog.yaml` pattern.

Decision:
- `service.slug: payment`
- Local repo: `../corevia-payment`
- GitLab path: `corevia/payment` (group `corevia`, no brand repetition, per the Corevia naming rule)
- Evidence: [service-repo.provision](../../../standards/patterns/service-repo.provision/README.md), [catalog.yaml](../../../bridge/values/service-repos/catalog.yaml)

### DEC-002 - IranTarakonesh callback scenario (server-to-server, no browser return)
Status: Accepted

Options:
- Scenario A: after payment, the customer's browser returns to our site (requires a `returnUrl` parameter, which is not documented in either IranTarakonesh reference document).
- Scenario B: only a server-to-server callback is sent from IranTarakonesh to us, and we do whatever is needed afterward.

Decision:
- The current requirement is Scenario B. Implementing `returnUrl` is explicitly out of scope for this roadmap (see the roadmap's Out of Scope section).
- Evidence: roadmap design conversation; [payment-service-irantarakonesh-business-spec.md](https://gitlab.example.invalid/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-business-spec.md) (Out of Scope section and BR-03); [payment-service-irantarakonesh-integration.md](https://gitlab.example.invalid/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-integration.md)

### DEC-003 - No Identity Server needed for the callback endpoint
Status: Accepted

Options:
- Use a Corevia Identity JWT policy (like the `Start`/`Verify` endpoints).
- A static shared secret exchanged only between us and IranTarakonesh, independent of Corevia's Identity Server.

Decision:
- `Callback/IranTarakonesh`, like the existing `Callback/Sep` pattern, is `AllowAnonymous` and authenticated with a shared secret, not a Corevia Identity policy. Standing up a dedicated Identity Server for this endpoint is not required.
- Evidence: review of `PaymentController.SepCallback` in `PaymentService.Api`.

### DEC-004 - Public callback domain
Status: Accepted

Options:
- `payment.example.invalid/IranTarakonesh/Callback` (dedicated subdomain)
- `example.invalid/Payment/IranTarakonesh/Callback` (path on the root domain)

Decision:
- `payment.example.invalid/IranTarakonesh/Callback` was chosen; it matches the existing subdomain convention (e.g. `proxmox.example.invalid`), gets its own independent Traefik router/cert, and lines up with the existing internal `Callback/{Provider}` route in `PaymentController`.
- Evidence: roadmap design conversation.

### DEC-005 - Callback network path restricted to server 157 only
Status: Accepted

Decision:
- The inbound IranTarakonesh callback must only be reachable through server 157 (the fixed/whitelisted IP registered with IranTarakonesh). Server 155 or any other server is not used for this path.
- Evidence: roadmap design conversation.

### DEC-006 - PaymentService source removal from market only after End-to-End sign-off
Status: Accepted

Decision:
- Removing `PaymentService` source from `corevia-market` (Roadmap Phase 8) is an irreversible action that requires a separate decision/approval, and only happens after Phase 7 (End-to-End) has passed; per `update_policy.requires_decision` in the roadmap values.
- Evidence: [payment-service-repo-migration-roadmap.values.yaml](../../.corevia/operations/payment-service-repo-migration-roadmap.values.yaml)

### DEC-007 - Phase 7 end-to-end test depth: callback endpoint only
Status: Accepted

Options:
- Test only the callback endpoint (no Identity Server needed): a real `refNum` is obtained directly from IranTarakonesh's test API and associated, manually/via a harness, with a test Payment row, then the callback is sent to the new endpoint.
- Test the full chain from `Start` (which carries a JWT policy) through `Verify` for real; this also requires standing up the Identity Server.

Decision:
- For this roadmap's Phase 7, only the callback endpoint is tested; standing up the Identity Server is not required. A full `Start`-through-`Verify` chain test (which needs Identity) is deferred to a separate effort outside this roadmap, or to a future phase of it.
- Evidence: user approval in the roadmap design conversation.

### DEC-008 - Consul/Vault naming convention for IranTarakonesh secrets
Status: Superseded by DEC-013

Options:
- Create a brand-new, independent Vault/Consul path for IranTarakonesh.
- Reuse `PaymentService`'s existing, live path (`nikplus/online-shop/prd/payment-service`, per `PaymentService/README.fa.md` and `PaymentService/docs/RUNTIME_MIGRATION_CHECKLIST.md`) and add new keys matching the existing `SEP_*` naming style.

Decision (Superseded — see DEC-013):
- ~~The existing path `nikplus/online-shop/prd/payment-service` is reused (not a separate one)~~ — superseded by DEC-013, since `corevia-payment`/IranTarakonesh does not belong to the nikplus customer and must not live under nikplus's namespace.
- The key names below (still valid, only the base path changed per DEC-013) carry an `IRANTARAKONESH_` prefix, matching the existing `SEP_*` keys exactly in style:
  - `IRANTARAKONESH_CLIENT_ID`
  - `IRANTARAKONESH_CLIENT_SECRET`
  - `IRANTARAKONESH_ACCESS_KEY_INVOICE` (invoice-issuance AccessKey)
  - `IRANTARAKONESH_ACCESS_KEY_REPORT` (transaction-report Access-Key — independent of the key above, per the technical contract)
  - `IRANTARAKONESH_MERCHANT_CODE`
  - `IRANTARAKONESH_CALLBACK_SHARED_SECRET` (the shared secret we hand to IranTarakonesh to authenticate its inbound callback)
  - `IRANTARAKONESH_BASE_URL` (production default: `https://apigateway.example.invalid`)
  - `IRANTARAKONESH_TEST_URL` (test default: `https://test.example.invalid`)
- These keys are loaded only from Vault/env; none of them go into appsettings, Consul (which is for non-sensitive config, not secrets), or committed code — the exact same rule already governing `SEP_TERMINAL_ID`/`SEP_CALLBACK_URL`.
- Evidence: `PaymentService/README.md` (Sep env var block), `PaymentService/docs/RUNTIME_MIGRATION_CHECKLIST.md`, `market/CustomerService/docs/specs/contracts.md` (Naming Contract section, confirming the same `{customer}/{project}/{environment}/{service}` rule for another service), [payment-service-irantarakonesh-integration.md](https://gitlab.example.invalid/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-integration.md) (Auth Model Summary section).

### DEC-009 - Public callback domain consistency with the existing pattern
Status: Accepted (2026-09-15, explicit user confirmation)

Original finding (now moot per DEC-014):
- DEC-004 chose `payment.example.invalid/IranTarakonesh/Callback` (a dedicated subdomain on Corevia's own infrastructure domain).
- The existing Sep service instead uses the merchant's own domain (`SEP_CALLBACK_URL=https://nikplusco.com/v1/api/Payment/Callback/Sep`), which raised the question of whether IranTarakonesh should match that pattern instead.
- **This comparison no longer applies**: per DEC-014, `corevia-payment` is not nikplus's service and has no reason to sit under `nikplusco.com`. The only real candidate is Corevia's own domain.

Decision:
- Public callback domain: `payment.example.invalid`.
- Full endpoint: `https://payment.example.invalid/v1/api/Payment/Callback/IranTarakonesh` (path matches the existing Sep endpoint's shape, `v1/api/Payment/Callback/{Provider}`, not DEC-004's original `/IranTarakonesh/Callback` ordering).
- Routing: public DNS (`payment.example.invalid` → `198.51.100.157`, ArvanCloud A record) → the existing canonical Traefik HTTPS ingress on `vpn-01` (already the sole active public ingress, confirmed complete per `vpn-traefik-ingress-migration-roadmap.md`) → `corevia-payment` on server 155 (`198.51.100.155:5283`), scoped with `path_prefix: /v1/api/Payment/Callback/IranTarakonesh` so only that one endpoint is publicly reachable through this route, not the whole API.
- This is exactly the same architecture already used for `vault.example.invalid`/`consul.example.invalid` (public DNS → Traefik on vpn-01 → a backend on server 155), reused rather than reinvented.

### DEC-010 - Rollback strategy for Phase 6 and Phase 8
Status: Accepted

Decision:
- **Phase 6 rollback (callback and network exposure):** since the callback path is defined through Traefik in a source-driven way (not a manual server edit), rollback means removing/disabling that route in its values file and reapplying — no code change or service redeploy needed. At the same time, disabling `provider = 2` at the provider-selection level (Phase 5) stops new invoices from being issued through IranTarakonesh, so no new transaction is routed down this path.
- **Phase 8 rollback (cutover):** the Gateway/Ocelot routing change toward `corevia-payment` in Phase 8 must be implemented so it can be reverted with a `git revert`/a simple value change back to the previous target (`corevia-market`). Per DEC-006, `PaymentService` source in `corevia-market` is not removed until Phase 7 fully passes; this implies a grace period after Phase 7 must also be observed before final source removal, so Phase 8 rollback remains possible.
- Evidence: [payment-service-repo-migration-roadmap.md](../roadmaps/services/payment-service-repo-migration-roadmap.md) Phases 6 and 8; DEC-006.

### DEC-011 - Deployment isolation on server 155, without colliding with the existing PaymentService
Status: Accepted

Finding: server 155 is `srv-nikplus-155` — nikplus's production application server, where every `market` service (including the current `PaymentService`) is deployed (per `bridge/values/vpn/vpn-01-srv-nikplus-155-*.yaml` and the real `deploy:payment-service` job in `market/.gitlab-ci.yml`). This server is **entirely different** from server 157 (which only handles the IranTarakonesh callback's network path via Traefik/vpn-01 — see the roadmap's Server Reference table).

Precise technical finding from `PaymentService/docker-compose.yml` and the `deploy:payment-service` job:
- Current image: `nexus.example.invalid:8083/payment-service:$PAYMENT_APP_VERSION`
- Current container name: `payment-service`
- Current host port: `5273:5273`
- Deploy path on server 155: `~/workspace/services/prod/payment-service/`
- Shared Docker networks: `services`, `data` (external)

Decision:
- `corevia-payment` deploys on that same server 155 (alongside the other market services), not a separate server.
- A fully separate namespace prevents collision with the existing instance:
  - Image name: `corevia-payment` (not `payment-service`) — i.e. `nexus.example.invalid:8083/corevia-payment:$VERSION`.
  - Container name: `corevia-payment` (not `payment-service`).
  - Deploy path on server 155: `~/workspace/services/prod/corevia-payment/` (separate from the existing `.../payment-service/`).
  - During the coexistence window (before Phase 8), the host port must differ from `5273` (e.g. a temporary test port), so the two containers never bind the same port at once; the final port/routing switch happens only in Phase 8 through the gateway, not by changing the production port.
  - ~~The same shared `services`/`data` networks are used (since `corevia-payment` still needs to talk to `OrderService`/`InvoiceService`/`CustomerService`/`NotificationService` on the same host)~~ — superseded by DEC-014: `corevia-payment` is not a nikplus service and has no logical need to share with nikplus's services. It can still deploy on server 155 (physically), but as a fully separate stack; connecting to the `services`/`data` network only happens if "Corevia Club" services themselves need to talk to each other, not to reach nikplus's services.
- Evidence: `PaymentService/docker-compose.yml`, `market/.gitlab-ci.yml` (`build:payment-service`/`deploy:payment-service` jobs), `bridge/values/vpn/vpn-01-srv-nikplus-155-*.yaml`.

### DEC-012 - Independent CI/CD, image, and versioning convention for corevia-payment
Status: Accepted

Decision:
- `corevia-payment` gets its own independent pipeline (Phase 4), but copies the build/push/deploy pattern from the existing `build:payment-service`/`deploy:payment-service` jobs in `market/.gitlab-ci.yml`, renamed per DEC-011 (`corevia-payment` instead of `payment-service`).
- Versioning: reuses the existing `PAYMENT_APP_VERSION` pattern from the service's `.env` file; for `corevia-payment`, the same key is kept (since the `.env` file migrates too) so the existing deploy scripts work without a logic change.
- Registry: the same `nexus.example.invalid:8083` (registered and already working), just with the new `corevia-payment` image name.
- Evidence: `market/.gitlab-ci.yml` lines 1986+ (`build:payment-service`), 2026+ (`deploy:payment-service`).

### DEC-013 - Independent Vault/Consul namespace: `corevia/club` (instead of nikplus's customer path)
Status: Accepted

New finding (per the user's explicit clarification):
- Vault and Consul are **first/central** services: every customer's per-environment config and secrets are read from them, following the existing rule `{customer}/{project}/{environment}/{service-slug}` (real precedent: `nikplus/online-shop/prd/payment-service`, Consul prefix; and `kv/nikplus/online-shop/prd/payment-service`, Vault secret path — from `PaymentService/README.fa.md` and `CustomerService/docs/specs/contracts.fa.md`).
- `corevia-payment` does not belong to the nikplus customer; it is the first service of an independent project called **"Corevia Club"**, which starts with payment and will have more services added to the same namespace later. So IranTarakonesh/`corevia-payment` keys must never sit under the `nikplus/...` path (a direct collision with nikplus's own payment configuration).

Options:
- A brand-new, independent namespace, structurally matching the existing rule but with `{customer}` = `corevia` and `{project}` = `club` (an internal/platform project, not a real customer like nikplus).
- A more generic namespace (`corevia/platform`) shared by every independent Corevia-owned service, not specific to this project.

Decision:
- New namespace: **`corevia/club`** (explicit user confirmation: "the same thing I said, `corevia/club`, aligned with Vault's and Consul's own naming/path rules").
- Consul prefix: `corevia/club/prd/payment-service` (same shape as the existing `nikplus/online-shop/prd/payment-service`; no extra prefix, per Consul's convention).
- Vault secret path: `kv/corevia/club/prd/payment-service` (same shape as the existing `kv/nikplus/online-shop/prd/payment-service`; same shared `kv/` mount, only a new customer folder — no new Vault mount needed).
- The `IRANTARAKONESH_*` keys listed in DEC-008 keep their exact names; only their base path changes from `nikplus/online-shop/prd/payment-service` to `corevia/club/prd/payment-service`.
- Since the user stated more services will be added to `corevia/club` later, the `{service-slug}` segment stays explicit (e.g. `.../prd/payment-service`) so adding the next service never requires restructuring the namespace.
- Evidence: explicit user confirmation in the roadmap design conversation; `CustomerService/docs/specs/contracts.md` (Consul prefix `nikplus/online-shop/prd/customer-service`, Vault secret path `nikplus/online-shop/prd/customer-service`); `PaymentService/README.fa.md` lines 96, 120-121 (`CONFIG_CENTER_PREFIX`, Consul prefix, the real Vault path `kv/nikplus/...`).

### DEC-014 - corevia-payment is the first service of the independent "Corevia Club" project, not a continuation/replacement of nikplus's real service
Status: Partially Superseded by DEC-018 (the "two unrelated codebases" premise was wrong — same underlying service, custom-configured per project; the config/namespace/data isolation below stays in force)

New finding (per the user's explicit clarification, correcting earlier assumptions in DEC-011 and Phases 4/8):
- This roadmap originally assumed `corevia-payment` would eventually replace nikplus's real `PaymentService` (via Phase 8 / Cutover), and until then would coexist with nikplus's database and services (OrderService, CustomerService, ...).
- The user clarified: the nikplus project is "a complete shop for a different customer" and entirely separate. `corevia-payment` is the first service of a **brand-new, independent project called "Corevia Club"** being stood up right now, with its own empty database, with no dependency on or sharing of nikplus's namespace or services.

Decision:
- `corevia-payment` will **never** replace nikplus's real service, and nikplus's real traffic will never be routed to it.
- **Phase 8 (Cutover and Market Decommission) is fully out of scope** and will not be executed; `PaymentService`'s source inside `corevia-market` stays exactly as-is for nikplus, permanently (per the user's explicit confirmation: "Phase 8/Cutover is out of scope").
- All of `corevia-payment`'s configuration — not just the IranTarakonesh keys — moves under the independent `corevia/club/prd/payment-service` namespace from the start (not `nikplus/online-shop/prd/payment-service`); this namespace also serves every future service added to the "Corevia Club" project. This extends DEC-013 (which covered only the IranTarakonesh keys; now it covers all config).
- DEC-011 needs revisiting: the assumption "shares the `services`/`data` network because it must talk to nikplus's OrderService/CustomerService" no longer holds; `corevia-payment` deploys on the same physical server 155 but as a fully separate stack with no logical need for nikplus's services.
- Evidence: explicit user confirmation in the roadmap design conversation.

### DEC-015 - Phase 4 counted complete at the CI/CD/deploy-mechanism level; full "healthy" deferred to Phase 5/6
Status: Accepted

Finding: after actually executing Phase 4 (build:payment → push → transfer → deploy on server 155), the `corevia-payment` container came up but crashed on its health check; the real log: `System.ArgumentException: JWT secret is not configured. Set JWT_SECRET environment variable`. This is not a CI/CD/deploy mechanism problem — every step (build, push to Nexus, image transfer to server 155 with a dedicated key, container coming up on port 5283 with zero contact with `payment-service`) genuinely worked end to end. The issue is that `.env` is intentionally blank per the no-raw-secrets rule (`JWT_SECRET=`, no Postgres connection configured yet), and the app cannot boot without these.

Decision:
- Phase 4 is counted **Complete** at this level: its goal was proving CI/CD independence and deploy isolation from `payment-service`, not full application runtime readiness.
- Providing a real `JWT_SECRET` (and later a real Postgres connection) — per user confirmation — is deferred to Phase 5/6, where the real `corevia/club` namespace also gets populated for the first time.
- Evidence: explicit user confirmation ("stop here for now, count Phase 4 done at this level"); the real `docker logs corevia-payment` output on server 155.

**Update (after the user approved continuing, "go ahead with either, infra first"): full "healthy" was also reached in this same session.**
By creating the real `corevia/club` Vault namespace (a new KV v2 mount, via a new `vault-kv-secret.reconcile` pattern built per the user's instruction since it didn't exist in the bridge), writing real `JWT_SECRET`/`POSTGRES_USER`/`POSTGRES_PASSWORD`/`PAYMENT_POSTGRES_DB` values into it, adding a project-owned Postgres container to `docker-compose.yml`, and fixing several real bugs along the way (a `$REGISTRY` variable-name collision between build/deploy, a wrong registry host for the postgres image, and most subtly: a blank `POSTGRES_HOST=` in `.env` silently defeating C#'s `??` fallback, since it only triggers on `null`, not an empty string) — the `corevia-payment` container became genuinely and fully healthy:
`{"status":"healthy","timestamp":"..."}` on `http://127.0.0.1:5283/health`, alongside the existing `payment-service`, untouched for 11 days on 5273.

### DEC-016 - PaymentService.Mcp is a sibling of PaymentService.Api, never a wrapper around it
Status: Accepted

Context: the user explicitly required, before any MCP code was written, that the MCP layer call the Application layer's MediatR commands/queries directly - the same ones the REST controllers dispatch to - never the REST API itself (not even over loopback HTTP). This mirrors Identity's own architecture exactly (`IdentityService.Mcp` references only `IdentityService.Application`/`Infrastructure`, never `IdentityService.Api`, enforced by CI).

Decision:
- `PaymentService.Mcp` references only `PaymentService.Application` and `PaymentService.Infrastructure`; it has no reference, direct or transitive, to `PaymentService.Api`.
- Enforced two ways: verified manually (`dotnet list PaymentService.Mcp/PaymentService.Mcp.csproj reference`) and by a new CI job (`validate:payment-mcp-boundary` in `.gitlab-ci.yml`) that fails the pipeline if this boundary is ever crossed in a future change.
- Evidence: explicit user instruction in this conversation ("لایه ام‌سی‌پی باید مستقیم از لایه اپلیکیشن استفاده کنه نه اینکه باز از لایه ای‌پی‌آی استفاده کنه"); `PaymentService.Mcp.csproj`'s `ItemGroup` comment recording the rule; `.gitlab-ci.yml`'s `validate:payment-mcp-boundary` job.

### DEC-017 - MCP access requires its own explicit scope grant; API scopes do not imply it
Status: Accepted

Context: mirroring Identity's `apiGrantDoesNotImplyMcp: true` governance rule (`market/.corevia/mcp/identity-service.yaml`), the question was whether holding a normal API scope (`payment.self`/`payment.write`) should automatically also grant the equivalent MCP tool, or whether MCP access needs its own separate grant.

Decision:
- Every `PaymentService.Mcp` tool requires its own `payment.mcp.*` scope (`payment.mcp.self.read`, `payment.mcp.self.write`, `payment.mcp.verify.sensitive`, `payment.mcp.admin.read`, `payment.mcp.admin.sensitive`) in the caller's token, checked independently of `payment.self`/`payment.write`. `SuperAdmin` still always short-circuits every tool, matching the real ASP.NET policies exactly.
- Practically, this means the Identity Server must issue these five new scopes as an explicit grant before any MCP tool becomes callable in production; no token today carries them, so every call fails closed (`insufficient_scope`) until that's done. This is by design, not a gap to silently work around.
- Evidence: `PaymentMcpExecutionContextResolver.cs`'s scope-check implementation; `corevia-payment/.corevia/mcp/payment-service.yaml`'s `permissionParity.apiGrantDoesNotImplyMcp: true`; verified via a real stdio smoke test where a self-signed JWT missing the `payment.mcp.self.read` scope was correctly denied and one carrying it was correctly allowed through to the real MediatR/EF Core path.

### DEC-018 - `corevia-payment` and nikplus's `PaymentService` are the same underlying service (custom-configured per project), superseding DEC-014's "two unrelated services" premise; market's local source is decommissioned in favor of the independent repo's published image

Status: Accepted

Context: DEC-014 assumed `corevia-payment` and nikplus's `PaymentService` inside `corevia-market` were two entirely separate, unrelated codebases that happened to share a name, and on that basis kept `PaymentService`'s full source permanently inside `corevia-market` (Phase 8 marked fully out of scope). The user has now clarified this premise was wrong: it is **the same service**, brought up with custom providers and configuration per project (nikplus runs only the `Sep` gateway under its own `nikplus/online-shop/prd/payment-service` namespace; `corevia-payment`/Corevia Club additionally runs the `IranTarakonesh` gateway under `corevia/club/prd/payment-service`) — not two different applications.

Decision:
- `corevia-payment`'s repository is the **single source of truth** for the Payment application's source code and its general/service-level documentation (specs, `AGENTS.md`, `README.md`, IranTarakonesh integration/business specs). `corevia-market`'s local `PaymentService/PaymentService.*` C# projects, `Dockerfile`, `AGENTS.md`, `README.md`, and `docs/specs/*` are removed — DEC-006's precondition ("only after Phase 7 End-to-End sign-off") is satisfied, since Phase 7's callback-endpoint verification already passed.
- What DEC-014 got right and stays unchanged: nikplus's deployment keeps its own database, its own `nikplus/online-shop/prd/payment-service` Consul/Vault namespace, its own network, and its own runtime configuration (`appsettings.json`, `.env`, `docker-compose.yml`) — none of that is shared with `corevia-payment`/Corevia Club's `corevia/club/prd/payment-service` namespace. Only the compiled application image is now shared; the data, secrets, and config per project remain fully isolated.
- `corevia-market`'s `build:payment-service`/`deploy:payment-service` CI jobs stop building the image from local source and instead pull the image `corevia-payment` already publishes (`${IMAGE_REGISTRY}/payment:$VERSION` on the shared Nexus registry), retag it as `${IMAGE_REGISTRY}/payment-service:$VERSION` to keep the existing deploy/health-check/container-naming contract unchanged, then deploy it with nikplus's own `.env`/`appsettings.json`/`docker-compose.yml` exactly as before. The Ocelot route file `PaymentService/ocelot.payment.json` and the deployment config files stay in `corevia-market` (they are market's own gateway/deploy concern, not application source) — only the C# source, its Dockerfile, and its service-level docs are removed.
- Extra capability present in the shared image but unconfigured for nikplus (e.g. the `IranTarakonesh` gateway) is inert by design: `AddIranTarakoneshBankGateway` only reads its own env/Vault keys if present and never throws at startup when they are absent, so nikplus's deployment is unaffected by carrying dormant code for a provider it does not use.
- Phase 8 ("Cutover and Market Decommission", retired under DEC-014) and Phase 11 ("Final Market Decommission of Payment Migration Artifacts") are both superseded/absorbed by this decision: this decommission is the real, executed version of what those phases described, scoped narrowly to source/docs (not nikplus's data, config, or running container).
- Evidence: explicit user confirmation in the roadmap design conversation; `PaymentService.BankGateway.IranTarakonesh/DependencyInjection.cs`'s `SetIfPresent`-guarded config binding (verified by reading the source directly).

### DEC-019 - Payment CI publishes artifacts only; Market owns manual Nikplus deployment

Status: Accepted

Context: The Payment image is shared application code, while runtime config and secrets remain deployment-specific. The user directed that deployments stay manual, that the Payment repository only build/validate, and that Nikplus deployment remain in Market.

Decision:
- `corevia-payment` validates and publishes immutable `corevia/payment:<Version>` artifacts only; its pipeline does not transfer images to a server or deploy a runtime.
- `corevia-market` pins the Nikplus deployment to the published image, retags/transfers it through `build:payment-service`, and deploys only through the existing manual `deploy:payment-service` job.
- The manual Market deploy recreates the Nikplus Payment container even when the image version is unchanged, because Consul/Vault configuration is loaded at process startup. This makes centralized configuration corrections take effect without a Payment image release.
- The Market deployment retains the Nikplus Consul/Vault namespace and runtime configuration. No Club deployment/configuration is changed by this decision.
- Payment image version `1.0.56` is read from `PaymentService.Api.csproj`; the Market `.env` pin names that published artifact. Market has no local Payment `.csproj`, so its change-policy validator must not require one for an image pin update.
- All Market deploy jobs remain manual.
- Evidence: explicit user direction in this task; `corevia-payment/.gitlab-ci.yml`; `corevia-market/.gitlab-ci.yml`; Market's runtime `.env`.

## Run / Usage
Before executing any roadmap phase, related decisions must move from `Open` to `Accepted`, `Rejected`, `Deferred`, or `Superseded`, and the evidence link must be recorded in the roadmap.

## Validation / Verification
- Every decision must have a Status, options (where applicable), and evidence.
- Accepted decisions must have a corresponding execution phase or spec in the roadmap.

## Troubleshooting
- If a decision still has no evidence, its Status stays `Open` or `Proposed` and the related roadmap phase does not start.
- If a decision's outcome affects naming, the callback auth model, or the public domain, the dependent roadmap must be updated at the same time.

## Change Log
- 2026-10-04: The manual Market Payment deploy now recreates the Nikplus container so startup-loaded Consul/Vault corrections take effect even when the published image version stays unchanged; Club remains out of scope.
- 2026-09-16: Added DEC-018 — `corevia-payment` and nikplus's `PaymentService` are the same underlying service (custom providers/config per project), not two unrelated codebases as DEC-014 assumed; partially supersedes DEC-014 (config/namespace/data isolation stays); `corevia-market`'s local `PaymentService` source/Dockerfile/service-level docs are removed in favor of the independent repo's published image, absorbing Phase 8/Phase 11's intent.
- 2026-09-16: Added DEC-016 (`PaymentService.Mcp` is a sibling of `PaymentService.Api`, enforced by CI) and DEC-017 (MCP access requires its own explicit `payment.mcp.*` scope grant, mirroring Identity's `apiGrantDoesNotImplyMcp` rule) after implementing Phase 9 (Kit migration) and Phase 10 (MCP server, full endpoint parity) on `feature/kit-migration-and-mcp`.
- 2026-09-15: Added DEC-015 — Phase 4 counted complete at the CI/CD/deploy-mechanism level; full application runtime readiness (JWT_SECRET, database) deferred to Phase 5/6, per explicit user confirmation after actually executing Phase 4.
- 2026-09-15: Added DEC-014 — `corevia-payment` is the first service of the independent "Corevia Club" project, not a replacement/continuation of nikplus's real service; Phase 8 (Cutover) is fully out of scope; all config (not just IranTarakonesh keys) moves under `corevia/club/prd/payment-service`; DEC-011's network-sharing assumption with nikplus's services needs revisiting.
- 2026-09-14: Created the initial decision backlog for the Payment repo migration and the IranTarakonesh provider; 7 decisions recorded as Accepted.
- 2026-09-14: Added DEC-008 (Vault/Consul naming convention, Accepted, grounded in `PaymentService`'s real, live path), DEC-009 (callback domain consistency with the real `nikplusco.com` pattern, **Open** — must close before Phase 6), and DEC-010 (Phase 6/8 rollback strategy, Accepted).
- 2026-09-14: Added DEC-011 (deployment isolation on server 155 — distinct from server 157 — with a separate namespace/image/port, grounded in the real existing `docker-compose.yml` and `gitlab-ci.yml`, Accepted) and DEC-012 (corevia-payment's independent CI/CD/image/versioning convention, Accepted).
- 2026-09-15: Added DEC-013 (independent Vault/Consul namespace `corevia/club` instead of the nikplus customer path; Accepted per explicit user confirmation) and superseded DEC-008's path choice; reason: `corevia-payment` does not belong to nikplus, and the "Corevia Club" project starts with payment but will have more services added to the same namespace later.

## Ownership
Platform Engineering, Backend Engineering
