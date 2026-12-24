[فارسی](./acceptance.fa.md)

# Monorepo Acceptance Spec

## SQL Server connection modes

- With only `SQLSERVER_HOST=server/Sepidar`, the connection targets `server\Sepidar`, database `Sepidar01`, and Integrated Security.
- With host, port, user, and password, SQL Login behavior is preserved.
- A user without a password fails with an actionable incomplete-credentials error.

## Notification Push Deployment
- The notification deploy job creates the persistent data directory and mounts `/data`; the runtime-provider workflow owns the derived Consul key provisioning.
- The repository package version is synchronized with the governance change.

## NikPlus Payment SEP Diagnostic
- A manual main-branch job reports server disk availability, the Payment container's HTTPS proxy setting, observed outbound address, and SEP's HTTP/status/error-code response.
- The diagnostic compares an HTTP/1.1 chunked SEP token request from the server with one sent from inside the Payment container (or through its network namespace); both response bodies are discarded after status metadata is recorded.
- The diagnostic also runs a small .NET 9 probe inside the live Payment image and network namespace, using `HttpClient.PostAsJsonAsync` and the effective SEP URL/path selected from container overrides, Consul, and appsettings.
- The probe reports only the target host/path, HTTP status, SEP status/error code, and token presence; its temporary files are removed at job exit and no service container is restarted.
- The diagnostic records only SEP's HTTP code, JSON status, error code, and whether a token was returned; it never prints or opens the token.
- The diagnostic reads only Consul's SEP `BaseUrl` and `TokenPath` entries and sanitizes URL user info/query values before reporting them.
- The job uses a unique synthetic reference, never displays credentials or the returned token, does not open the payment page, does not confirm a payment, and does not restart Payment or Basket.

## Release Gate
- Updated service specs exist for all changed behavior.
- Updated AGENTS guidance exists for changed workflow/rules.
- Version bump policy is satisfied when required by change impact.
- Merge requests are blocked unless the `merge_request_event` pipeline reaches the governance gate successfully.
- Merge-request pipelines do not run service build/deploy jobs; they validate governance before merge only.
- Direct pushes to `develop` run governance stages before any build/deploy stages.
- Root-repository governance does not replace the independent CI/CD flows of `infrastructure/` or `../corevia-nikplus-ui`.
- Root build/deploy pipelines fail before build when required version, docs, or specs updates are missing for changed services, shared extensions, or repository workflow files governed by the monorepo source.
- A backend-only `develop` commit still creates a valid pipeline while documentation publication remains outside this repository.
- A `develop` commit that changes root docs runs source documentation governance checks without starting a publication job.
- A `develop` commit that fixes repository-level GitLab workflow rules can still surface build jobs for the impacted services so fresh images are buildable without an extra no-op service commit.
- Root Docusaurus source/config/deploy artifacts remain in the repository and are not deleted by the temporary CI suspension.
- Backend service Dockerfiles and compose defaults use `nexus.example.invalid:8083` for Docker pull/build base image references, without an HTTP/HTTPS URL scheme.
- Docker build/publish scripts push service images to the canonical Nexus Docker registry at `nexus.example.invalid:8083`.
- Backend Dockerfiles consume the `NUGET_SOURCE` build argument before `dotnet restore`, and CI defaults point to the Nexus NuGet hosted endpoint.
- Backend Dockerfiles keep `dotnet restore` cacheable across normal source edits by copying only `*.csproj`, `Corevia.sln`, `global.json`, and `NuGet.config` before restore.
- Backend compose files pass the common `DOCKER_REGISTRY` build argument for base image resolution.
- The repository Docker build tool includes every backend service Dockerfile, including DidarSyncService.

- Root documentation source files remain in the repository and are not deleted by application changes.
- Changed services run `AddConfigLoaderExtension(...)` before options binding.
- Centralized config/secrets/discovery integration is validated against Consul/Vault contracts.
- For any centralized runtime migration/change:
  - local `appsettings.json` / real `.env` audit is documented,
  - unused and duplicate local keys are removed,
  - Consul config keys, Vault secrets, and Consul discovery entries are created with the mandated naming contract,
  - runtime provider access is verified with real credentials/tokens,
  - merged runtime values are verified in `IConfiguration`,
  - centralized bootstrap failures are not silent and are logged/raised with approved shared patterns,
  - at least one real smoke test passes for a config/secret dependent endpoint,
  - local runtime files are reviewed and corrected after migration.

## System Regression Gate
- Every backend Compose config resolves to `json-file` with `max-size=20m` and `max-file=5`.
- Production logging filters noisy framework categories below Warning while application Information logs remain available.
- Sepidar downstream curl diagnostics are absent at Information level and authorization values remain masked when Debug is enabled.
- Auth flow stability (send/verify/resend/refresh)
- Cart and checkout consistency under concurrent user actions
- Invoice/reporting paging and ordering correctness

## Last Updated
- 2026-05-25

- 2026-08-05
