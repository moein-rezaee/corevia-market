[فارسی](./README.fa.md)

# SepidarExtension


- `Interfaces`:
- `Services`:

## DI
  ```csharp
  using SepidarExtension;

  builder.Services.AddHttpClientRestExtension(builder.Configuration);
  builder.Services.AddSepidarExtension(builder.Configuration);
  ```
  ```csharp
  using SepidarExtension.Interfaces;
  using SepidarExtension.Services;

  public class MyService
  {
      private readonly ISepidarClient _client;

      public MyService(ISepidarClient client)
      {
          _client = client;
      }

      public Task RegisterAsync(string serial, CancellationToken ct)
      {
          var options = new SepidarClientOptions
          {
              BaseUrl = configuration["SEPIDAR_BASE_URL"]!,
              Serial = serial,
              RegisterEndpoint = "/api/Devices/Register",
              UsersLoginEndpoint = "/api/users/login",
              IntegrationIdLength = 4,
              GenerationVersion = 112,
              Username = configuration["LOGIN_USERNAME"]!,
              Password = configuration["LOGIN_PASSWORD"]!
          };

          return _client.RegisterAsync(options, ct);
      }
  }
  ```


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
