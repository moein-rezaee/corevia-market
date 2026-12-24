[فارسی](./README.fa.md)

# 🔐 User Verification Script


Automated OTP-based user verification for NikPlus authentication system.

## Overview

This script automates the complete OTP login flow:
1. Send OTP code to phone number
2. **Read OTP code via `otp-reader` script**
3. Verify code and obtain JWT tokens

If `Identity/Verify` returns a temporary server error (`5xx` / `server_error`), the script requests a fresh OTP and retries automatically.

## Prerequisites

- SSH access to the server (required by otp-reader)
- Python 3 with `cryptography`, or local `openssl` + `xxd`
- curl installed
- **`otp-reader/read.sh` must be executable**

```bash
# Install Python dependency (recommended for otp-reader)
pip3 install cryptography

# Make scripts executable
chmod +x verify.sh
chmod +x ../otp-reader/read.sh
```

## Dependencies

| Script | Purpose |
|--------|---------|
| `otp-reader/read.sh` | Reads and decrypts OTP codes from Redis |

## Quick Start

```bash
# Basic usage
./verify.sh 09123456789

# Get JSON output only
./verify.sh 09123456789 --json

# Custom server
./verify.sh 09123456789 -s 192.0.2.100 -p 5270
```

## Options

| Option | Description | Default |
|--------|-------------|---------|
| `-s, --server` | Server address | `198.51.100.155` |
| `-p, --port` | Identity service port | `5270` |
| `--max-attempts` | Retry count for Send/Read/Verify cycle | `3` |
| `-j, --json` | Raw JSON output | `false` |
| `-h, --help` | Show help | - |

## How It Works

### Step 1: Send OTP
```
POST http://server:5270/v1/api/Identity/Send
Body: {"phoneNumber": "09123456789"}
```

### Step 2: Read OTP (via otp-reader)
```bash
# Internally calls:
../otp-reader/read.sh 09123456789 -s server --quiet
```

### Step 3: Verify & Get Token
```
POST http://server:5270/v1/api/Identity/Verify
Body: {"phoneNumber": "09123456789", "code": "123456"}
```

## Output Example

```
╔══════════════════════════════════════════════════════════════╗
║       🚀 User Verification System - NikPlus       ║
╚══════════════════════════════════════════════════════════════╝

ℹ️  Phone Number: 09123456789
ℹ️  Server: 198.51.100.155:5270

[1/3] 📱 Sending OTP code...
✅ OTP code sent
[2/3] 🔓 Reading OTP code via otp-reader...
✅ OTP Code: 123456
[3/3] 🔑 Verifying code and getting token...

╔══════════════════════════════════════════════════════════════╗
║              ✅ Authentication Successful!              ║
╠══════════════════════════════════════════════════════════════╣
║ 🔑 Access Token:
║ eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3...
╠══════════════════════════════════════════════════════════════╣
║ 🔒 Refresh Token:
║ a1b2c3d4-e5f6-7890-abcd-ef1234567890
╚══════════════════════════════════════════════════════════════╝

ℹ️  Token saved to file: /tmp/nikplus_token_09123456789.json
```

## JSON Output Mode

Use `--json` flag for scripting:

```bash
TOKEN=$(./verify.sh 09123456789 --json | jq -r '.accessToken')
echo "Access Token: $TOKEN"
```

## Token File

After successful verification, tokens are saved to:
```
/tmp/nikplus_token_<phone>.json
```

## Used By

| Script | How |
|--------|-----|
| `device-register/register.sh` | Uses `-P` option for auto-login |

## Troubleshooting

| Error | Solution |
|-------|----------|
| "otp-reader script not found" | Make sure `../otp-reader/read.sh` exists and is executable |
| "Failed to read OTP code" | Check otp-reader configuration and SSH access |
| "Invalid phone number format" | Use format: 09xxxxxxxxx |
| "Error verifying OTP code" | Code may have expired, try again |

## License

MIT License - See [LICENSE](.../LICENSE) for details.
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
- 2026-04-30: Added automatic retry flow for temporary `Identity/Verify` failures with fresh OTP fetch per attempt.
- 2026-04-29: Updated the default Identity host to `198.51.100.155` so OTP send/verify uses the live runtime server by default.
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
