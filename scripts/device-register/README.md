[فارسی](./README.fa.md)

# 📱 Device Registration Script

Register a device serial in Sepidar Gateway for the NikPlus e-commerce platform.

## Purpose

Provide the operational command and configuration reference for registering a device serial in Sepidar Gateway.

## Scope

This document covers authentication, remote execution, registration, caching, output, and troubleshooting for `register.sh`.

## Configuration

The script uses the defaults documented below and supports environment overrides for SSH credentials. Runtime-sensitive values should be supplied through the command line or the runtime environment.

## Run / Usage

Run `register.sh` with the device serial as the first argument, followed by an authentication method and any optional connection flags. See [Quick Start](#quick-start) and [Common Commands](#common-commands).

## Quick Start

The device serial is the first positional argument and must contain at least three characters:

```bash
./register.sh <device_serial> -P <superadmin_phone>
```

Example:

```bash
./register.sh ABC123456 -P 09123456789
```

The command connects to `198.51.100.155:5090`, obtains a JWT through `verify-user`, and sends the serial to Sepidar Gateway.

> The authentication account must have the **SuperAdmin** role.

## Prerequisites

- `bash` and `curl`
- `jq` (optional; used for JSON parsing)
- `verify-user/verify.sh` and its dependencies when using `-P`
- SSH access to the server when the server is not local
- A SuperAdmin JWT, token file, or phone number

Make the script executable if needed:

```bash
chmod +x register.sh
```

## Authentication

Use one of the following methods. The serial must always be supplied separately as the first argument.

### Phone number (`-P`, `--phone`)

Runs `../verify-user/verify.sh` and obtains a fresh token:

```bash
./register.sh ABC123456 -P 09123456789
```

If no token option is supplied, the script falls back to its built-in default phone number: `09150501658`.
For predictable and auditable runs, pass `-P` explicitly or use `-t`/`-f`.

### Existing JWT (`-t`, `--token`)

```bash
./register.sh ABC123456 -t "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

### Token JSON file (`-f`, `--token-file`)

The file must contain an `accessToken` property, such as the JSON produced by `verify-user`:

```bash
./register.sh ABC123456 -f /tmp/nikplus_token_09123456789.json
```

## Options

| Option | Description | Default |
|--------|-------------|---------|
| `<device_serial>` | Device serial; first positional argument, minimum 3 characters | Required |
| `-t, --token <jwt>` | SuperAdmin JWT access token | - |
| `-P, --phone <phone>` | Phone number used by `verify-user` | `09150501658` |
| `-f, --token-file <path>` | JSON file containing `accessToken` | - |
| `-s, --server <address>` | Sepidar server address | `198.51.100.155` |
| `-p, --port <port>` | Sepidar Gateway port | `5090` |
| `-u, --ssh-user <user>` | SSH user for remote execution | `leader` |
| `-i, --identity-file <path>` | SSH private key path | `$HOME/.ssh/ar-online-shop-privatekey.pem` |
| `-w, --ssh-password <password>` | SSH password, if key authentication is not used | - |
| `--force` | Ignore the cached result and register again | `false` |
| `-j, --json` | Print raw JSON output | `false` |
| `-v, --verbose` | Print detailed request/response information | `false` |
| `-h, --help` | Show command help | - |

The SSH user, key, and password can also be set with `REGISTER_DEVICE_SSH_USER`, `REGISTER_DEVICE_SSH_KEY`, and `REGISTER_DEVICE_SSH_PASSWORD` (or the corresponding deployment/SSH variables used by the script).

## Common Commands

```bash
# Recommended: get a fresh token with a SuperAdmin phone number
./register.sh ABC123456 -P 09123456789

# Register with an existing JWT
./register.sh ABC123456 -t "$SUPERADMIN_JWT"

# Register using a token file and return machine-readable JSON
./register.sh ABC123456 -f /tmp/nikplus_token_09123456789.json --json

# Re-run registration for a serial that has a cached result
./register.sh ABC123456 -P 09123456789 --force

# Use a custom server and gateway port
./register.sh ABC123456 -P 09123456789 -s 192.0.2.100 -p 5090
```

## How It Works

1. Uses a supplied JWT or token file, or calls `verify-user` with the selected phone number.
2. Checks connectivity to Sepidar Gateway.
3. Sends the following request:

   ```http
   POST http://<server>:<port>/gateway/v1/api/Devices/Register
   Authorization: Bearer <superadmin-jwt>
   Content-Type: application/json

   {"serial":"<device_serial>"}
   ```

4. Prints the Sepidar response and, for a successful registration, saves it to `/tmp/sepidar_device_<serial>.json`.

## Cache and Repeated Runs

- Successful responses are cached in `/tmp/sepidar_device_<serial>.json`.
- A later run for the same serial returns the cached response without calling the register endpoint.
- Use `--force` to bypass the cache and call the endpoint again.
- An upstream HTTP 400 response with code `10008101`, or an equivalent “already registered” message, is treated as an idempotent success and cached.

## Output

Human-readable mode displays the server, serial, registration status, returned Sepidar token (when present), and cache path.

Use `--json` for scripts and automation:

```bash
./register.sh ABC123456 -P 09123456789 --json > registration.json
```

In JSON mode, the command prints the raw upstream response on success. On failure it prints an error response and exits with a non-zero status.

## Troubleshooting

| Error | Cause | Solution |
|-------|-------|----------|
| `Device serial is required` | No serial was supplied in JSON mode | Pass the serial as the first argument |
| `Device serial must be at least 3 characters` | Serial is too short | Provide the complete serial |
| `Authentication required` | No usable token was found | Use `-t`, `-f`, or an explicit `-P` |
| `401 Unauthorized` | JWT is invalid or expired | Obtain a fresh token with `-P` |
| `403 Forbidden` | Account lacks permissions | Use a SuperAdmin account |
| `Cannot connect to SepidarGateway server` | Server or SSH connectivity problem | Check `-s`, `-p`, SSH credentials, and service health |
| `verify-user script not found or not executable` | Auto-login dependency is unavailable | Check `../verify-user/verify.sh` and its executable bit |

## Dependencies

```text
otp-reader/read.sh
        ↓
verify-user/verify.sh
        ↓
device-register/register.sh
```

## Validation / Verification

```bash
bash -n register.sh
../../scripts/docs/audit.sh
```

## Change Log

- 2026-05-01: Fixed idempotency in `register.sh`: successful responses are cached in both normal and `--json` modes, and upstream `already registered` (`10008101`) is treated as a cached success.
- 2026-04-29: Updated the default Sepidar Gateway host to `198.51.100.155` so registration targets the live runtime server.
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership

- Owner: Platform Engineering

## License

MIT License - See [LICENSE](.../LICENSE) for details.
