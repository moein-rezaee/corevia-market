[فارسی](./README.fa.md)

# 🔑 OTP Code Reader


Read OTP codes from Redis cache for already sent verification codes.

## Overview

This script reads and decrypts OTP codes directly from Redis cache. It's the **base script** used by other scripts in this toolchain.

## Prerequisites

- SSH access to the server
- Python 3 with `cryptography`, or local `openssl` + `xxd`

```bash
# Install Python dependency
pip3 install cryptography

# Or verify shell-based fallback tools exist
openssl version
xxd -h

# Make executable
chmod +x read.sh
```

## Quick Start

```bash
# Read OTP for phone number
./read.sh 09123456789

# Get only the code (for scripting)
./read.sh 09123456789 --quiet

# Custom server
./read.sh 09123456789 -s 192.0.2.100
```

## Options

| Option | Description | Default |
|--------|-------------|---------|
| `-s, --server` | Server address | `198.51.100.155` |
| `-u, --ssh-user` | SSH username | `leader` |
| `-i, --identity-file` | SSH private key path | `~/.ssh/ar-online-shop-privatekey.pem` |
| `-w, --ssh-password` | SSH password | `OTP_READER_SSH_PASSWORD` / `SSH_PASSWORD` env |
| `-k, --key` | Cache encryption key | (built-in) |
| `-r, --redis-pass` | Redis password | (built-in) |
| `-q, --quiet` | Output only the OTP code | `false` |
| `-h, --help` | Show help | - |

## Output Example

### Normal Mode
```
🔑 OTP code for 09123456789: 123456
```

### Quiet Mode
```
123456
```

## How It Works

1. Connect to server via SSH
2. Read encrypted OTP from Redis (`otp:<phone>` key)
3. Decrypt using AES-256-CBC
4. Display the code

## Used By

- **`verify-user/verify.sh`** - Uses this script to read OTP after sending

## Use Cases

- Retrieve OTP code after sending via API
- Debugging authentication issues
- Automation scripts that need OTP codes

## Scripting Example

```bash
# Get OTP code and use it
OTP=$(./read.sh 09123456789 --quiet)
if [[ -n "$OTP" ]]; then
    echo "OTP Code: $OTP"
fi
```

## Troubleshooting

| Error | Solution |
|-------|----------|
| "OTP code not found" | Code expired or not sent yet |
| "Python3 is not installed" | Install Python 3 |
| "No supported OTP decryptor is available" | Install `cryptography` or ensure `openssl` + `xxd` exist |
| "Permission denied (publickey,password)" | Verify the SSH user, pass `-i /path/to/key.pem`, or export `OTP_READER_SSH_PASSWORD` |
| "Invalid phone number format" | Use format: 09xxxxxxxxx |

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
- 2026-04-29: Switched the default SSH user to `leader` and added password-based SSH fallback via `OTP_READER_SSH_PASSWORD` / `SSH_PASSWORD`.
- 2026-04-29: Added SSH identity-file support with default project key path `~/.ssh/ar-online-shop-privatekey.pem`.
- 2026-04-29: Updated the default runtime server to `198.51.100.155` so OTP reads target the live host.
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
