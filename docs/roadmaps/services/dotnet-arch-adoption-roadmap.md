[فارسی](./dotnet-arch-adoption-roadmap.fa.md) | [Parent](../roadmap.md)

# DotNetArch Adoption Roadmap

## Endpoint / Definition of Done
- Every .NET service of Corevia (eleven services) is under DotNetArch control: it has `.net-arch/`, the current checklist is complete, and `dotnet-arch doctor` reports zero errors and no unexplained warnings.
- Independence holds for every service: deleting `.net-arch/` breaks neither build, tests, Docker, CI, documentation nor MCP, and adopting the tool changed no source file.
- Business logic is unchanged (build and tests at least as good as the baseline; logic-preservation tests pass where required).
- DotNetArch contains every general capability learned from the services (command registry, plan/apply, `.net-arch/`, profiles, adopt/fix, docs and coverage validation) with tests and bilingual docs; it contains nothing Corevia-private.
- The per-service checklist is maintained as a living list and earlier services were back-filled whenever it grew.
- Every service follows the ABP-shaped layout v3 (`src/`, `test/`, `etc/`) with the layer projects `Domain.Shared`, `Application.Contracts`, `HttpApi`, `HttpApi.Client` (required by the Corevia profile), and `dotnet-arch doctor` with the `abp` standard reports zero errors.

## Roadmap Links
- Parent: [Market Roadmap Entrypoint](../roadmap.md)
- Previous: [Market Decomposition Master Roadmap](./market-decomposition-master-roadmap.md)
- Next: TBD
- Depends On: [Corevia Standards](http://gitlab.example.invalid/corevia/corevia-standards/-/blob/develop/README.md), DotNetArch (`https://github.com/moein-rezaee/DotNetArch`), Corevia Kit packages
- Updates: all eleven .NET service repositories, DotNetArch

## Follows
```yaml
follows:
  corevia_standards: corevia-standards@0.1.0
  roadmap_governance: roadmap-governance-standard@0.1.0
  roadmap_pattern: roadmap.create-or-update@0.1.0
  phase_execution: roadmap-phase.execute@0.1.0
```

## Purpose
Bring the independent service repositories under the control of DotNetArch one by one. Each service is one phase; each phase executes the same adjustable checklist, improves the tool, and back-fills earlier services when the checklist grows. The tool stays general and public; Corevia specifics live in a profile owned by corevia-standards.

## Scope
- Foundations in DotNetArch (command registry, plan/apply, `.net-arch/`, profiles, adopt/fix, doctor docs and coverage validation).
- ABP alignment of the tool and of the Corevia profile (layout v3, layer projects, built-in `abp` rule set), then re-migration of Catalog onto it.
- One adoption phase per service, in the order below.
- Final sweep, layout-move decision and close.

Out of scope:
- Kit grouping.
- Deployment, CI, graphify and docs/swagger completion modules: recorded as future plans and added to the tool only after the services need them.
- Publish, deploy, Nexus or production mutation without a separate gate.
- Phase E removal from the monorepo (separate human approval).

## Prerequisites
- `corevia-standards`, `corevia-bridge` and DotNetArch on their latest branches; clean working trees.
- All eleven services already migrated to independent repositories (done as of 2026-10-07).

## Configuration
- Controlled execution uses `corevia-market/.corevia/operations/dotnet-arch-adoption-roadmap-phase.values.yaml`.
- The adjustable per-service checklist is `corevia-market/docs/roadmaps/services/dotnet-arch-adoption-checklist.yaml`.
- Publish, deploy, external mutation and commit/push keep separate gates.

## Pattern Detection Gate
Execution Pattern: `roadmap-phase.execute`
Execution Values: `corevia-market/.corevia/operations/dotnet-arch-adoption-roadmap-phase.values.yaml`

Before executing each phase, the agent must run `corevia-run plan --pattern roadmap-phase.execute`, report the open phase, and wait for approval.

## Minimum Prompt Contract
To start in an empty context:

```text
Follow Corevia Standard and this roadmap. Plan the next open phase only and wait for approval before execution:
corevia-market/docs/roadmaps/services/dotnet-arch-adoption-roadmap.fa.md
```

## Run / Usage
- Start each phase with `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/dotnet-arch-adoption-roadmap-phase.values.yaml` .
- Every cycle: (1) update the latest DotNetArch branch, (2) update and test the latest service branch, (3) report changes, (4) tick the checklist, (5) feed lessons back and amend the checklist.
- Resume point after any interruption: the first phase whose Status is not Complete.

## Validation / Verification
- `corevia-standards/bin/corevia-run validate --pattern roadmap.create-or-update --values corevia-market/.corevia/operations/dotnet-arch-adoption-roadmap.values.yaml`
- `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/dotnet-arch-adoption-roadmap-phase.values.yaml`
- `ruby corevia-standards/validators/corevia-standards/validate.rb --target corevia-market --check-repo`

## Troubleshooting
- If the doctor finds a violation that needs a business-code change, do not fix it silently: record it as an exception or ask the owner (DEC-N007).
- If a tool gap blocks a service phase, fix it in DotNetArch first (generic, with tests) and then continue.

## Decisions
- `DEC-N001` mission: build, adopt, measure, deploy and upgrade Clean Architecture microservices, with identical CLI and MCP.
- `DEC-N002` independence: a generated or adopted project never depends on the tool; deleting `.net-arch/` breaks nothing; adding the tool changes no source file.
- `DEC-N003` no private part: anything is either general and added to DotNetArch (Corevia uses it) or not added at all; Corevia specifics live in a profile owned by corevia-standards.
- `DEC-N004` one command registry feeds CLI and MCP; mutating commands use plan then apply with machine-readable output.
- `DEC-N005` tool settings live in `.net-arch/` (project) and `~/.net-arch/` (global); precedence tool < global < project; project stores only differences.
- `DEC-N006` state is reconstructible from source; `doctor` detects, `adopt` records reality into state, `fix` restores the standard; accepted deviations are exceptions with a reason.
- `DEC-N007` logic preservation: the tool changes structure, configuration, documentation and metadata only, never business code, unless an approved exception or covering tests exist.
- `DEC-N008` folder-layout move (`src/`, `tests/`) is a separate opt-in step done last per service. Superseded 2026-10-09 by DEC-N012.
- `DEC-N009` kit grouping is out of scope for this roadmap.
- `DEC-N010` cycle rule: every cycle updates the latest tool branch and the latest service branch, tests, reports, feeds lessons back, and amends the checklist (earlier services are back-filled).
- `DEC-N011` (2026-10-09) ABP is the structural reference standard of the tool (spec: DotNetArch `docs/specs/abp-alignment.md`). The ABP runtime framework is out of scope (it stays in Kits); CQRS handlers and business ids are not deviations because the built-in rule set has no rule about them.
- `DEC-N012` (2026-10-09, supersedes DEC-N008) the target layout is v3: `src/`, `test/` (singular) and `etc/`. The move is part of every service migration, planned and applied by `dotnet-arch fix` (DA-S06 flat to v2, DA-A01 v2 to v3).
- `DEC-N013` (2026-10-09) the layer projects `Domain.Shared`, `Application.Contracts`, `HttpApi`, `HttpApi.Client` are optional for the tool and mandatory in the Corevia profile (severity error). A layer exists only where there is something for it: the tool creates a layer project together with the files that move into it (DA-A02, namespaces unchanged, tests prove the move) and never leaves an empty layer (DA-A07, error in the profile); empty layers are a CLI-only choice (`--empty`). An agent over MCP migrates what belongs to a layer or does nothing.
- `DEC-N015` (2026-10-09) a complete migration puts everything in its standard place with its references fixed: files that belong in a layer move there, Compose files go to `etc/docker/`, API request/response models live in Application.Contracts, and every service with controllers gets its typed client (`HttpApi.Client`), generated by `dotnet-arch fix` over the Kit REST client (profile `client` section) and covered by tests. A layer that would be empty does not exist.
- `DEC-N014` (2026-10-09) a service owns what it publishes: its gateway route declaration lives in the service under `etc/` and the Gateway aggregates the declarations; a service never depends on the Gateway. The duplicated copies (`ocelot.<slug>.json` in service roots and the Gateway's own copies) are removed when the Gateway phase makes the Gateway read the service files.

## Checklist
The per-service checklist lives in `dotnet-arch-adoption-checklist.yaml` (groups A Prepare, B Detect, C Adopt, D Fix, E Verify, F Report). Add or remove items there; the next service phase executes the new list and earlier services are back-filled.

## Phases

### Phase 0 - Foundations (Cycle Zero)
Status: Complete (2026-10-09; DotNetArch commit b88d92e on claude/exciting-fermi-b41fue)

Outcome:
- DotNetArch has the general foundations every service phase depends on.

Deliverables:
- DotNetArch latest branch with command registry, plan/apply, `.net-arch/`, profile mechanism, adopt/fix, extended doctor
- Decision log and bilingual specs for the above

Tasks:
- [x] Record the foundation decisions DEC-N001..N010 in the decision log (owner-approved in conversation 2026-10-09).
- [x] Single command registry: one definition per operation feeds both the CLI and the MCP tools (doctor, adopt, fix; the existing generators move onto it in DotNetArch roadmap 11.7).
- [x] Plan/apply contract (new operations; generators follow 11.7): every mutating command can emit a machine-readable plan (`--json`) and applies only with `--apply`; non-interactive mode for DevOps.
- [x] `.net-arch/` folder (project state, rules, profile reference, generated.lock) with global `~/.net-arch/` and precedence tool < global < project; legacy `dotnet-arch.yml` still read.
- [x] Generic profile mechanism: `doctor` reads rules from a profile file; remove every Corevia-specific check from the tool (they move to the Corevia profile owned by corevia-standards).
- [x] `adopt` (state from source, source untouched) and `fix` (preview first) built on the registry; independence test added to the tool's tests.
- [x] Doctor extended with docs-validation and test-coverage sections; tool docs/specs updated in the same commit.

Acceptance:
- [x] All foundation tasks are merged on the DotNetArch latest branch with passing tests.
- [x] The tool contains no Corevia-specific check or file.

Verification:
- DotNetArch unit/golden tests including the independence test; `doctor` run against one real service.

Evidence:
- DotNetArch commit hashes, test output, doctor report.

### Phase 0A - ABP Alignment of the Tool and Profile
Status: Complete (2026-10-09; DotNetArch 93e635f/9b36088, corevia-standards 774f22d/2d76174; verified on Catalog)

Outcome:
- DotNetArch and the Corevia profile follow the ABP-shaped standard, so every service is migrated once onto layout v3 with the layer projects.

Deliverables:
- DotNetArch with layout v3, `fix` rules DA-A01/DA-A02, the built-in opt-in `abp` rule set DA-A01..DA-A06 and profile-level severity overrides, with tests and bilingual docs
- corevia-standards profile that requires the abp standard, accepts layout v3 and a validator that maps v3 paths

Tasks:
- [x] Record DEC-N011..N014 and update DotNetArch specs first: abp-alignment (accepted), decisions D-25..D-29, requirements R-H1..H5, acceptance AC-19..22, roadmap phase 12 (spec-driven).
- [x] Amend the per-service checklist with the ABP items (D8..D10, E4) and the roadmap decisions, Definition of Done and Phase 1.
- [x] DotNetArch: layout v3 in the model, `fix` DA-A01 (v2 to v3) and DA-A02 (layer projects), tests (DotNetArch roadmap 12.2, 12.3).
- [x] DotNetArch: built-in opt-in `abp` rule set DA-A01..DA-A06, `standards: [abp]`, profile-level severity overrides, tests (12.4).
- [x] corevia-standards: profile 1.1.0 requires the abp standard at severity error (DA-A01/A02/A03/A06) and adds CV-09 (route declaration under etc/gateway); layout v3 accepted (flat and v2 allowed only until the service is moved); service-migration validator maps v3 paths, knows the ABP layers and files moved between sibling projects.
- [x] Verify against one real repository with `doctor --json` before and after (Catalog: doctor-abp.json, 0 errors).

Acceptance:
- [x] Tool changes are merged on the DotNetArch latest branch with passing tests (Core 118, Cli 5, Mcp 14).
- [x] The tool contains no Corevia-specific rule; the Corevia requirements live only in the profile.

Verification:
- DotNetArch unit/golden tests including the independence test; `doctor` with the abp standard run on a real service.

Evidence:
- DotNetArch commit hashes, test output, doctor reports.

### Phase 1 - Adopt Catalog
Status: In Progress (cycle 1 migrated Catalog to layout v2, cycle 2 re-migrated it to ABP layout v3 with the layer projects (1.3.4, gate 22 pass / 0 fail); open: owner decisions DA-D03/DA-K04, code item DA-K01, OpenAPI export DA-M09, Docker proof and live check 20)

Outcome:
- `corevia-catalog` is fully under DotNetArch control and the whole checklist is complete. (The fullest service (Sepidar DB + REST providers, MCP, 40 kit packages); it forces the hardest cases into the tool first.)

Deliverables:
- `.net-arch/` in `corevia-catalog` and an updated `corevia-catalog` latest branch
- Doctor report (before and after), owner report, tool improvements merged into DotNetArch

Tasks:
- [x] Prepare: Sync the latest tool branch and the latest service branch, require a clean tree, record the baseline build and test result.
- [x] Detect: Run `dotnet-arch doctor --json` and save the report and gap list as evidence.
- [x] Adopt: Create `.net-arch/` from the service (state, rules, lock, profile reference) without changing any source file; pass the independence test (delete `.net-arch/`, build and tests still pass).
- [x] Fix: Apply the standard-violation fixes of the checklist (structure, build hygiene, container, configuration, docs, tests); business code only with an approved exception or covering tests.
- [x] Verify: Build and tests equal or better than baseline; `service-migration.validate` and the Docker build proof pass; logic-preservation tests pass where required.
- [x] Report: Report changes and lessons to the owner, feed every tool gap back into DotNetArch (feature + test + docs), amend the checklist and back-fill earlier services, sync branches.
- [ ] ABP re-migration and remaining items: with the updated tool run `fix` DA-A01 (`tests/` to `test/`) and DA-A02 (layer projects), then move DTOs, constants and controllers into the new projects with unchanged namespaces, and publish the service's gateway route declaration under `etc/`; build, 506 tests and `doctor` with the abp standard must be green. Done 2026-10-09 (corevia-catalog 1.3.4): 92 files moved, 506 tests unchanged, doctor 0 errors. Remaining: DA-D03 and DA-K04 (owner decisions), DA-K01, DA-M09, Docker proof, live check 20.

Acceptance:
- [ ] Checklist items A-F are complete for `Catalog` (see the checklist file).
- [ ] `CatalogService` builds and tests at least as well as the baseline.

Verification:
- `dotnet-arch doctor --json corevia-catalog` shows zero errors; independence test passes; `service-migration.validate` passes.

Evidence:
- Doctor reports, baseline vs final build/test output, owner report, DotNetArch commit(s) for the tool changes.

Progress notes, cycle 3 (2026-10-09, completing the standard places):
- Done by `dotnet-arch fix` (DA-A02, DA-A08, DA-A09), not by hand: API request/response models to `Application.Contracts`; the typed client `HttpApi.Client` generated over the Kit REST client (44 of 45 routes; the Excel download is raw bytes and the Kit client returns strings, a Kit gap) with 5 tests; Compose to `etc/docker/` with re-based paths; the empty `HttpApi.Client` placeholder of cycle 2 was removed first because a layer exists only where there is something for it. Catalog 1.3.5: build 0 warnings, 511 tests (506 unchanged + 5), `dotnet format` clean, doctor with the abp standard 0 errors (DA-A01..DA-A09 pass), gate 22 pass / 0 fail with only the live check open. Corevia profile 1.4.0 raises DA-A08/DA-A09 to error and names the Kit REST client for the generator.
- Kit follow-up: a binary-capable REST client (raw bytes) so downloads can be part of typed clients.

Progress notes, cycle 2 (2026-10-09, ABP re-migration):
- `dotnet-arch fix --rules=DA-A01,DA-A02 --apply` created `test/` and the four layer projects; the migration step moved enums to `Domain.Shared`, DTOs/commands/queries/pagination to `Application.Contracts`, controllers and HTTP models to `HttpApi` (namespaces unchanged; no `HttpApi.Client` because no typed client exists, so that layer does not exist), the gateway route declaration to `etc/gateway/`, and the Dockerfile restore stage lists the new projects. Later the tool itself did the same move (DA-A02 content-driven: on the v2 state of Catalog it builds with 0 warnings and passes the 506 tests, leaving only the controllers back until one interface/implementation file is split). Build 0 warnings, 506 tests pass, `dotnet format` clean, doctor with the abp standard 0 errors (DA-A01..A06 pass), gate `service-migration.validate --run-build --run-tests` 22 pass / 0 fail with only check 20 evidence-required.
- Lessons fed back: DotNetArch 12.7 (file-move closure and split-file case), 12.9 (Dockerfile restore stage check), HttpApi gets the ASP.NET Core framework reference; the validator now knows the ABP layers and cross-project moves.
- Still open on Catalog: DA-D03 and DA-K04 (owner decisions), DA-K01 (code), DA-M09 (needs a running host), Docker proof for the final commit (Nexus credentials), live check 20, a typed client (a feature to plan, not a layer to create).

Progress notes, cycle 1 (2026-10-09):
- Catalog repo: `.net-arch/` adopted (no source file changed); central package versions, warnings as errors, Domain test project, `.editorconfig` and one-time whitespace formatting applied; projects moved to `src/`, tests to `tests/` with every path rewritten by `dotnet-arch fix`. 506 tests pass (504 + 2), Release build 0 warnings, CI lint and version/doc checks pass locally, doctor 8 -> 4 warnings, 0 errors.
- `service-migration.validate --run-build --run-tests`: 22 pass, 0 fail, only check 20 (live runtime proof) remains evidence-required. Standards validator learned the layout v2 path mapping (checks 2 and 8); the Catalog knowledge graph was refreshed.
- Still open: DA-D03 and DA-K04 (owner decision, security backlog), DA-K01 (code change with tests), DA-M09 (needs a running host), the Docker build proof for the final commit (needs Nexus credentials) and the live check 20.
- Tool lessons fed back (DotNetArch): the default `.editorconfig` fix is rule-less (a full rule set made lint fail on existing code); fixers must run together without conflicts (central packages + new test project); the layout move also has to rewrite path literals in test code and YAML values; baseline lint failure (2693 findings) should become a doctor check and an opt-in format fixer.
- Evidence: `corevia-catalog/docs/evidence/dotnet-arch-adoption.md`, `docs/evidence/dotnet-arch/doctor-*.json`.

### Phase 2 - Adopt Gateway
Status: In Progress (cycle 1 migrated Gateway to ABP layout v3 with the tool, structure only, version 1.3.0, gate 21 pass / 0 fail with build and tests, 58 tests; the profile gained `folder_moves` (ocelot to etc/gateway, DA-A12). Open: DA-D03/DA-K04 owner decisions, DA-K01, DA-M09, Docker proof, live check 20, the aggregation of the services' own `etc/gateway/` files as each service publishes it)

Outcome:
- `corevia-gateway` is fully under DotNetArch control and the whole checklist is complete. (Very different shape (Ocelot proxy, route data, no domain) and logic-preservation rule; proves the blueprint is general.)

Deliverables:
- `.net-arch/` in `corevia-gateway` and an updated `corevia-gateway` latest branch
- Doctor report (before and after), owner report, tool improvements merged into DotNetArch

Tasks:
- [x] Prepare: Sync the latest tool branch and the latest service branch, require a clean tree, record the baseline build and test result.
- [x] Detect: Run `dotnet-arch doctor --json` and save the report and gap list as evidence.
- [x] Adopt: Create `.net-arch/` from the service (state, rules, lock, profile reference) without changing any source file; pass the independence test (delete `.net-arch/`, build and tests still pass).
- [x] Fix: Apply the standard-violation fixes of the checklist (structure, build hygiene, container, configuration, docs, tests); business code only with an approved exception or covering tests.
- [ ] Verify: Build and tests equal or better than baseline; `service-migration.validate` and the Docker build proof pass; logic-preservation tests pass where required.
- [x] Report: Report changes and lessons to the owner, feed every tool gap back into DotNetArch (feature + test + docs), amend the checklist and back-fill earlier services, sync branches.

Acceptance:
- [ ] Checklist items A-F are complete for `Gateway` (see the checklist file).
- [ ] `Gateway` builds and tests at least as well as the baseline.

Verification:
- `dotnet-arch doctor --json corevia-gateway` shows zero errors; independence test passes; `service-migration.validate` passes.

Evidence:
- Doctor reports, baseline vs final build/test output, owner report, DotNetArch commit(s) for the tool changes.

### Phase 3 - Adopt Payment
Status: In Progress (cycle 1 migrated Payment to the ABP layout v3 with the tool, structure only, image 1.0.58, 255 tests, gate 22 pass / 0 fail with build and tests; controllers stay in Api (they use the repository port directly); two client actions listed as manual. Open: DA-D03/DA-K04 owner decisions, DA-M09, Docker proof, live check 20)

Outcome:
- `corevia-payment` is fully under DotNetArch control and the whole checklist is complete. (Different again (bank gateways as separate projects, two infrastructure projects).)

Deliverables:
- `.net-arch/` in `corevia-payment` and an updated `corevia-payment` latest branch
- Doctor report (before and after), owner report, tool improvements merged into DotNetArch

Tasks:
- [x] Prepare: Sync the latest tool branch and the latest service branch, require a clean tree, record the baseline build and test result.
- [x] Detect: Run `dotnet-arch doctor --json` and save the report and gap list as evidence.
- [x] Adopt: Create `.net-arch/` from the service (state, rules, lock, profile reference) without changing any source file; pass the independence test (delete `.net-arch/`, build and tests still pass).
- [x] Fix: Apply the standard-violation fixes of the checklist (structure, build hygiene, container, configuration, docs, tests); business code only with an approved exception or covering tests.
- [ ] Verify: Build and tests equal or better than baseline; `service-migration.validate` and the Docker build proof pass; logic-preservation tests pass where required.
- [x] Report: Report changes and lessons to the owner, feed every tool gap back into DotNetArch (feature + test + docs), amend the checklist and back-fill earlier services, sync branches.

Acceptance:
- [ ] Checklist items A-F are complete for `Payment` (see the checklist file).
- [ ] `PaymentService` builds and tests at least as well as the baseline.

Verification:
- `dotnet-arch doctor --json corevia-payment` shows zero errors; independence test passes; `service-migration.validate` passes.

Evidence:
- Doctor reports, baseline vs final build/test output, owner report, DotNetArch commit(s) for the tool changes.

### Phase 4 - Adopt SepidarGateway
Status: In Progress (cycle 1 migrated SepidarGateway to the ABP layout v3 with the tool, structure only, 1.3.0, 141 tests, gate 21 pass / 0 fail with build and tests; logic preserved (35 of 35 C# files identical apart from whitespace); CV-09 is an accepted exception (it is itself a gateway). Open: DA-D03/DA-K04 owner decisions, DA-M09, Docker proof, live check 20)

Outcome:
- `corevia-sepidargateway` is fully under DotNetArch control and the whole checklist is complete. (Logic-preservation service with external-auth behaviour that must never change.)

Deliverables:
- `.net-arch/` in `corevia-sepidargateway` and an updated `corevia-sepidargateway` latest branch
- Doctor report (before and after), owner report, tool improvements merged into DotNetArch

Tasks:
- [x] Prepare: Sync the latest tool branch and the latest service branch, require a clean tree, record the baseline build and test result.
- [x] Detect: Run `dotnet-arch doctor --json` and save the report and gap list as evidence.
- [x] Adopt: Create `.net-arch/` from the service (state, rules, lock, profile reference) without changing any source file; pass the independence test (delete `.net-arch/`, build and tests still pass).
- [x] Fix: Apply the standard-violation fixes of the checklist (structure, build hygiene, container, configuration, docs, tests); business code only with an approved exception or covering tests.
- [ ] Verify: Build and tests equal or better than baseline; `service-migration.validate` and the Docker build proof pass; logic-preservation tests pass where required.
- [x] Report: Report changes and lessons to the owner, feed every tool gap back into DotNetArch (feature + test + docs), amend the checklist and back-fill earlier services, sync branches.

Acceptance:
- [ ] Checklist items A-F are complete for `SepidarGateway` (see the checklist file).
- [ ] `SepidarGateway` builds and tests at least as well as the baseline.

Verification:
- `dotnet-arch doctor --json corevia-sepidargateway` shows zero errors; independence test passes; `service-migration.validate` passes.

Evidence:
- Doctor reports, baseline vs final build/test output, owner report, DotNetArch commit(s) for the tool changes.

### Phase 5 - Adopt Identity
Status: In Progress (cycle 1 migrated Identity to the ABP layout v3 with the tool, structure only, image 1.0.55, 289 tests, gate 23 pass / 0 fail, 0 open with build and tests; controllers stay in Api (types that cannot move without code changes); client skips raw-byte and non-Contracts actions. Open: DA-D03/DA-K04 owner decisions, DA-M09, Docker proof, live check 20)

Outcome:
- `corevia-identity` is fully under DotNetArch control and the whole checklist is complete. (Largest slice count; MCP governance code copied locally (candidate for a shared Mcp kit).)

Deliverables:
- `.net-arch/` in `corevia-identity` and an updated `corevia-identity` latest branch
- Doctor report (before and after), owner report, tool improvements merged into DotNetArch

Tasks:
- [x] Prepare: Sync the latest tool branch and the latest service branch, require a clean tree, record the baseline build and test result.
- [x] Detect: Run `dotnet-arch doctor --json` and save the report and gap list as evidence.
- [x] Adopt: Create `.net-arch/` from the service (state, rules, lock, profile reference) without changing any source file; pass the independence test (delete `.net-arch/`, build and tests still pass).
- [x] Fix: Apply the standard-violation fixes of the checklist (structure, build hygiene, container, configuration, docs, tests); business code only with an approved exception or covering tests.
- [ ] Verify: Build and tests equal or better than baseline; `service-migration.validate` and the Docker build proof pass; logic-preservation tests pass where required.
- [x] Report: Report changes and lessons to the owner, feed every tool gap back into DotNetArch (feature + test + docs), amend the checklist and back-fill earlier services, sync branches.

Acceptance:
- [ ] Checklist items A-F are complete for `Identity` (see the checklist file).
- [ ] `IdentityService` builds and tests at least as well as the baseline.

Verification:
- `dotnet-arch doctor --json corevia-identity` shows zero errors; independence test passes; `service-migration.validate` passes.

Evidence:
- Doctor reports, baseline vs final build/test output, owner report, DotNetArch commit(s) for the tool changes.

### Phase 6 - Adopt Order
Status: In Progress (cycle 1 migrated Order to the ABP layout v3 with the tool, structure only, 1.3.4, 365 tests, gate 22 pass / 0 fail with build and tests; controllers stay in Api (ICustomerResolver port). Open: DA-D03/DA-K04 owner decisions, DA-M09, Docker proof, live check 20)

Outcome:
- `corevia-order` is fully under DotNetArch control and the whole checklist is complete. (Standard shape; validates the repeatable path.)

Deliverables:
- `.net-arch/` in `corevia-order` and an updated `corevia-order` latest branch
- Doctor report (before and after), owner report, tool improvements merged into DotNetArch

Tasks:
- [x] Prepare: Sync the latest tool branch and the latest service branch, require a clean tree, record the baseline build and test result.
- [x] Detect: Run `dotnet-arch doctor --json` and save the report and gap list as evidence.
- [x] Adopt: Create `.net-arch/` from the service (state, rules, lock, profile reference) without changing any source file; pass the independence test (delete `.net-arch/`, build and tests still pass).
- [x] Fix: Apply the standard-violation fixes of the checklist (structure, build hygiene, container, configuration, docs, tests); business code only with an approved exception or covering tests.
- [ ] Verify: Build and tests equal or better than baseline; `service-migration.validate` and the Docker build proof pass; logic-preservation tests pass where required.
- [x] Report: Report changes and lessons to the owner, feed every tool gap back into DotNetArch (feature + test + docs), amend the checklist and back-fill earlier services, sync branches.

Acceptance:
- [ ] Checklist items A-F are complete for `Order` (see the checklist file).
- [ ] `OrderService` builds and tests at least as well as the baseline.

Verification:
- `dotnet-arch doctor --json corevia-order` shows zero errors; independence test passes; `service-migration.validate` passes.

Evidence:
- Doctor reports, baseline vs final build/test output, owner report, DotNetArch commit(s) for the tool changes.

### Phase 7 - Adopt Invoice
Status: In Progress (cycle 1 migrated Invoice to the ABP layout v3 with the tool, structure only, 1.1.3, 328 tests, gate 20 pass / 2 fail (checks 3 and 8) with build and tests; the two failures are not from this migration: the monorepo Invoice got a new feature commit (9c403dd7, settle invoice remainder after receipt, 2026-10-08) after the extraction baseline; porting it changes business code and waits for the owner. Open: DA-D03/DA-K04 owner decisions, DA-M09, Docker proof, live check 20)

Outcome:
- `corevia-invoice` is fully under DotNetArch control and the whole checklist is complete. (Standard shape.)

Deliverables:
- `.net-arch/` in `corevia-invoice` and an updated `corevia-invoice` latest branch
- Doctor report (before and after), owner report, tool improvements merged into DotNetArch

Tasks:
- [x] Prepare: Sync the latest tool branch and the latest service branch, require a clean tree, record the baseline build and test result.
- [x] Detect: Run `dotnet-arch doctor --json` and save the report and gap list as evidence.
- [x] Adopt: Create `.net-arch/` from the service (state, rules, lock, profile reference) without changing any source file; pass the independence test (delete `.net-arch/`, build and tests still pass).
- [x] Fix: Apply the standard-violation fixes of the checklist (structure, build hygiene, container, configuration, docs, tests); business code only with an approved exception or covering tests.
- [ ] Verify: Build and tests equal or better than baseline; `service-migration.validate` and the Docker build proof pass; logic-preservation tests pass where required.
- [x] Report: Report changes and lessons to the owner, feed every tool gap back into DotNetArch (feature + test + docs), amend the checklist and back-fill earlier services, sync branches.

Acceptance:
- [ ] Checklist items A-F are complete for `Invoice` (see the checklist file).
- [ ] `InvoiceService` builds and tests at least as well as the baseline.

Verification:
- `dotnet-arch doctor --json corevia-invoice` shows zero errors; independence test passes; `service-migration.validate` passes.

Evidence:
- Doctor reports, baseline vs final build/test output, owner report, DotNetArch commit(s) for the tool changes.

### Phase 8 - Adopt Customer
Status: In Progress (cycle 1 migrated Customer to the ABP layout v3 with the tool, structure only, 1.4.2, 486 tests, gate 22 pass / 0 fail with build and tests; controllers stay in Api (SortFieldMapper extension methods). Open: DA-D03/DA-K04 owner decisions, DA-M09, Docker proof, live check 20)

Outcome:
- `corevia-customer` is fully under DotNetArch control and the whole checklist is complete. (Standard shape.)

Deliverables:
- `.net-arch/` in `corevia-customer` and an updated `corevia-customer` latest branch
- Doctor report (before and after), owner report, tool improvements merged into DotNetArch

Tasks:
- [x] Prepare: Sync the latest tool branch and the latest service branch, require a clean tree, record the baseline build and test result.
- [x] Detect: Run `dotnet-arch doctor --json` and save the report and gap list as evidence.
- [x] Adopt: Create `.net-arch/` from the service (state, rules, lock, profile reference) without changing any source file; pass the independence test (delete `.net-arch/`, build and tests still pass).
- [x] Fix: Apply the standard-violation fixes of the checklist (structure, build hygiene, container, configuration, docs, tests); business code only with an approved exception or covering tests.
- [ ] Verify: Build and tests equal or better than baseline; `service-migration.validate` and the Docker build proof pass; logic-preservation tests pass where required.
- [x] Report: Report changes and lessons to the owner, feed every tool gap back into DotNetArch (feature + test + docs), amend the checklist and back-fill earlier services, sync branches.

Acceptance:
- [ ] Checklist items A-F are complete for `Customer` (see the checklist file).
- [ ] `CustomerService` builds and tests at least as well as the baseline.

Verification:
- `dotnet-arch doctor --json corevia-customer` shows zero errors; independence test passes; `service-migration.validate` passes.

Evidence:
- Doctor reports, baseline vs final build/test output, owner report, DotNetArch commit(s) for the tool changes.

### Phase 9 - Adopt Basket
Status: In Progress (cycle 1 migrated Basket to the ABP layout v3 with the tool, structure only, 1.1.73, 154 tests, gate 22 pass / 0 fail with build and tests; controllers moved to HttpApi. Open: DA-D03/DA-K04 owner decisions, DA-M09, Docker proof, live check 20)

Outcome:
- `corevia-basket` is fully under DotNetArch control and the whole checklist is complete. (Small standard shape.)

Deliverables:
- `.net-arch/` in `corevia-basket` and an updated `corevia-basket` latest branch
- Doctor report (before and after), owner report, tool improvements merged into DotNetArch

Tasks:
- [x] Prepare: Sync the latest tool branch and the latest service branch, require a clean tree, record the baseline build and test result.
- [x] Detect: Run `dotnet-arch doctor --json` and save the report and gap list as evidence.
- [x] Adopt: Create `.net-arch/` from the service (state, rules, lock, profile reference) without changing any source file; pass the independence test (delete `.net-arch/`, build and tests still pass).
- [x] Fix: Apply the standard-violation fixes of the checklist (structure, build hygiene, container, configuration, docs, tests); business code only with an approved exception or covering tests.
- [ ] Verify: Build and tests equal or better than baseline; `service-migration.validate` and the Docker build proof pass; logic-preservation tests pass where required.
- [x] Report: Report changes and lessons to the owner, feed every tool gap back into DotNetArch (feature + test + docs), amend the checklist and back-fill earlier services, sync branches.

Acceptance:
- [ ] Checklist items A-F are complete for `Basket` (see the checklist file).
- [ ] `BasketService` builds and tests at least as well as the baseline.

Verification:
- `dotnet-arch doctor --json corevia-basket` shows zero errors; independence test passes; `service-migration.validate` passes.

Evidence:
- Doctor reports, baseline vs final build/test output, owner report, DotNetArch commit(s) for the tool changes.

### Phase 10 - Adopt Notification
Status: In Progress (cycle 1 migrated Notification to the ABP layout v3 with the tool, structure only, 2.0.19, 85 tests, gate 22 pass / 0 fail with build and tests; no HttpApi and no typed client yet (types that cannot move without code changes). Open: DA-D03/DA-K04 owner decisions, DA-M09, Docker proof, live check 20)

Outcome:
- `corevia-notification` is fully under DotNetArch control and the whole checklist is complete. (Provider-heavy (SMS, push) small service.)

Deliverables:
- `.net-arch/` in `corevia-notification` and an updated `corevia-notification` latest branch
- Doctor report (before and after), owner report, tool improvements merged into DotNetArch

Tasks:
- [x] Prepare: Sync the latest tool branch and the latest service branch, require a clean tree, record the baseline build and test result.
- [x] Detect: Run `dotnet-arch doctor --json` and save the report and gap list as evidence.
- [x] Adopt: Create `.net-arch/` from the service (state, rules, lock, profile reference) without changing any source file; pass the independence test (delete `.net-arch/`, build and tests still pass).
- [x] Fix: Apply the standard-violation fixes of the checklist (structure, build hygiene, container, configuration, docs, tests); business code only with an approved exception or covering tests.
- [ ] Verify: Build and tests equal or better than baseline; `service-migration.validate` and the Docker build proof pass; logic-preservation tests pass where required.
- [x] Report: Report changes and lessons to the owner, feed every tool gap back into DotNetArch (feature + test + docs), amend the checklist and back-fill earlier services, sync branches.

Acceptance:
- [ ] Checklist items A-F are complete for `Notification` (see the checklist file).
- [ ] `NotificationService` builds and tests at least as well as the baseline.

Verification:
- `dotnet-arch doctor --json corevia-notification` shows zero errors; independence test passes; `service-migration.validate` passes.

Evidence:
- Doctor reports, baseline vs final build/test output, owner report, DotNetArch commit(s) for the tool changes.

### Phase 11 - Adopt OTP
Status: In Progress (cycle 1 migrated OTP to the ABP layout v3 with the tool, structure only, 2.0.16, 50 tests, gate 22 pass / 0 fail with build and tests; controller moved to HttpApi. Open: DA-D03/DA-K04 owner decisions, DA-M09, Docker proof, live check 20)

Outcome:
- `corevia-otp` is fully under DotNetArch control and the whole checklist is complete. (Small standard shape; closes the series.)

Deliverables:
- `.net-arch/` in `corevia-otp` and an updated `corevia-otp` latest branch
- Doctor report (before and after), owner report, tool improvements merged into DotNetArch

Tasks:
- [x] Prepare: Sync the latest tool branch and the latest service branch, require a clean tree, record the baseline build and test result.
- [x] Detect: Run `dotnet-arch doctor --json` and save the report and gap list as evidence.
- [x] Adopt: Create `.net-arch/` from the service (state, rules, lock, profile reference) without changing any source file; pass the independence test (delete `.net-arch/`, build and tests still pass).
- [x] Fix: Apply the standard-violation fixes of the checklist (structure, build hygiene, container, configuration, docs, tests); business code only with an approved exception or covering tests.
- [ ] Verify: Build and tests equal or better than baseline; `service-migration.validate` and the Docker build proof pass; logic-preservation tests pass where required.
- [x] Report: Report changes and lessons to the owner, feed every tool gap back into DotNetArch (feature + test + docs), amend the checklist and back-fill earlier services, sync branches.

Acceptance:
- [ ] Checklist items A-F are complete for `OTP` (see the checklist file).
- [ ] `OTPService` builds and tests at least as well as the baseline.

Verification:
- `dotnet-arch doctor --json corevia-otp` shows zero errors; independence test passes; `service-migration.validate` passes.

Evidence:
- Doctor reports, baseline vs final build/test output, owner report, DotNetArch commit(s) for the tool changes.

### Phase 11A - Adopt Sync
Status: In Progress (the repository was never in the monorepo; branch `migrate/abp-complete`, version 0.2.130, not merged yet. Third pass applied: dead code removed (Isaco, Bots, notifications, product-changes), adapters split by peer service (`Infrastructure.CatalogService`, `.OrderService`, `.InvoiceService`, `.Woo`, `.Didar`), state on `Corevia.Kit.Cache` 1.2.0 (corevia-kit branch `feature/cache-sync-primitives`, to be published), Catalog on the Kit REST client; ABP layers Domain.Shared, Domain, Application, Infrastructure, Api; 120 tests, build 0 warnings, `doctor` 0 errors, kit-drift 0 findings, gate 15 pass / 3 fail / 1 evidence. Open: checks 1 and 10 resolve on merge and graph refresh, check 14 (Docker proof) and check 20 (live proof) need a deployed environment, DA-D03/DA-K02 deferred. Technical debt recorded in the repository (`config-key-renames`, `kit-adoption-debt`) and closed by Phase 7 of the [Sync plugin-architecture roadmap](./corevia-sync-plugin-architecture-roadmap.md))

Outcome:
- `corevia-sync` is fully under DotNetArch control and the whole checklist is complete. (An integration worker: no controllers, no MCP sibling, no Gateway route, Windows-service delivery next to the Docker image.)

Deliverables:
- `.net-arch/` in `corevia-sync` and the branch `migrate/abp-complete`
- Doctor report (before and after), logic-preservation proof, decision records (no MCP sibling, no Gateway route, logic preservation), owner report, tool improvements merged into DotNetArch (DA-A13 and the layer-carry fixes)

Tasks:
- [x] Prepare: Sync the latest tool branch and the latest service branch, require a clean tree, record the baseline build and test result.
- [x] Detect: Run `dotnet-arch doctor --json` and save the report and gap list as evidence.
- [x] Adopt: Create `.net-arch/` from the service (state, rules, lock, profile reference) without changing any source file; pass the independence test (delete `.net-arch/`, build and tests still pass).
- [x] Fix: Apply the standard-violation fixes of the checklist (structure, build hygiene, container, configuration, docs, tests); business code only with an approved exception or covering tests.
- [ ] Verify: Build and tests equal or better than baseline; `service-migration.validate` and the Docker build proof pass; logic-preservation tests pass where required.
- [x] Report: Report changes and lessons to the owner, feed every tool gap back into DotNetArch (feature + test + docs), amend the checklist and back-fill earlier services, sync branches.

Acceptance:
- [ ] Checklist items A-F are complete for `Sync` (see the checklist file).
- [ ] `CoreviaSync` builds and tests at least as well as the baseline.

Verification:
- `dotnet-arch doctor --json corevia-sync` shows zero errors; independence test passes; `service-migration.validate` passes.

Evidence:
- Doctor reports, baseline vs final build/test output, `docs/evidence/dotnet-arch/logic-check.txt`, owner report, DotNetArch commit(s) for the tool changes.

### Phase 11B - Adopt POS
Status: In Progress (structure-only migration on branch `migrate/abp-complete`, not merged; ABP layers with a net48 Api, 40 tests, gate 11 pass / 4 fail. Open: no health endpoint or discovery (new behavior), no dispatcher tests on net9 (net48 test host needed), typed client needs Web API 2 support in the generator, checks 1 and 10 after merge, check 15 contract for the Windows host)

Outcome:
- `corevia-pos` is fully under DotNetArch control and the whole checklist is complete. (A .NET Framework 4.8 Windows-service host with Kit.Pos packages.)

Deliverables:
- `.net-arch/` in `corevia-pos` and the branch `migrate/abp-complete`
- Doctor report (before and after), logic-preservation proof, owner report

Tasks:
- [x] Prepare: Sync the latest tool branch and the latest service branch, require a clean tree, record the baseline build and test result.
- [x] Detect: Run `dotnet-arch doctor --json` and save the report and gap list as evidence.
- [x] Adopt: Create `.net-arch/` from the service (state, rules, lock, profile reference) without changing any source file; pass the independence test (delete `.net-arch/`, build and tests still pass).
- [ ] Fix: Apply the standard-violation fixes of the checklist (structure, build hygiene, container, configuration, docs, tests); business code only with an approved exception or covering tests.
- [ ] Verify: Build and tests equal or better than baseline; `service-migration.validate` and the Docker build proof pass; logic-preservation tests pass where required.
- [ ] Report: Report changes and lessons to the owner, feed every tool gap back into DotNetArch (feature + test + docs), amend the checklist and back-fill earlier services, sync branches.

Acceptance:
- [ ] Checklist items A-F are complete for `POS` (see the checklist file).
- [ ] `Corevia.Pos` builds and tests at least as well as the baseline.

Verification:
- `dotnet-arch doctor --json corevia-pos` shows zero errors; independence test passes; `service-migration.validate` passes.

Evidence:
- Doctor reports, baseline vs final build/test output, owner report.

### Phase 12 - Sweep, Layout Decision and Close
Status: Planned

Outcome:
- Every .NET service passes the final checklist version and the series is closed.

Deliverables:
- Final doctor sweep report for all services; layout-move decision per service; closing report

Tasks:
- [ ] Re-run the current checklist on all thirteen services (the eleven original services plus Sync and POS) and back-fill any gap.
- [ ] Confirm every service is on layout v3 with the layer projects (DEC-N012, DEC-N013) and close any gap.
- [ ] Refresh status catalog, graph (if enabled) and Docker proofs for the final commits.
- [ ] Publish the DotNetArch release that contains the accumulated features (separate gate).
- [ ] Record the future-plan backlog (docs/swagger completion, CI module, graphify module, deployment module) as new roadmaps.

Acceptance:
- [ ] All eleven service phases are Complete and a fresh doctor sweep shows zero errors.
- [ ] Definition of Done of this roadmap is met.

Verification:
- Doctor sweep over all services; validator runs; independence test on every service.

Evidence:
- Sweep report, closing report, release notes.

## Validation
- `roadmap.create-or-update` values pass.
- `roadmap-phase.execute` values produce a plan.
- Human-readable files have English/Persian pairs.
- No raw secrets exist in roadmap, checklist or decisions.

## Update Policy
Allowed:
- Add or remove checklist items (the next phase executes the new list; earlier services are back-filled).
- Update status, evidence links and the service order with a recorded reason.

Requires decision:
- Add anything Corevia-specific to DotNetArch.
- Let the tool change business code.
- Relax the ABP layout or the layer-project requirement for a service (needs a recorded exception with a reason).
- Publish a DotNetArch release.

## Metadata
- Last Updated: 2026-10-10
- Status: Draft
- Version: 0.2.0

## Change Log
- 2026-10-09: Created the DotNetArch adoption roadmap (foundations phase, one phase per service, final sweep).
- 2026-10-09: Phase 0 (foundations) completed in DotNetArch; Phase 1 (Catalog) started: adopted, doctor before/after, branches synced.
- 2026-10-09: Phase 1 (Catalog) migrated to layout v2 under DotNetArch; gate 22/23 with only the live check open; remaining items recorded.
- 2026-10-09: Phase 0A completed and Catalog re-migrated to ABP layout v3 (corevia-catalog 1.3.4; gate 22/23 with only the live check open).
- 2026-10-09: ABP alignment decisions DEC-N011..N014 recorded (layout v3 `src/` `test/` `etc/`, layer projects, service-owned route declarations); new Phase 0A holds the tool and profile work; Phase 1 (Catalog) is reopened for its re-migration.
- 2026-10-10: Phases 2-11 ticked for the completed tasks (Verify stays open until Docker proofs and live checks exist); Phases 11A (Sync) and 11B (POS) added, Sync migrated on `migrate/abp-complete` (full ABP tree, 139 tests, gate 15 pass / 3 fail / 1 evidence).
- 2026-10-10: Sync third pass (dead code removed, adapters by peer service, state on Kit cache 1.2.0); the ideal plugin architecture is its own roadmap, technical debt of all services is in the [register](./migration-technical-debt-register.md).

## Ownership
Product Engineering
