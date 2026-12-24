[فارسی](./README.fa.md)

# 🛠️ NikPlus Scripts


Automation scripts for the NikPlus Online Shop platform.

## 📁 Script Catalog

| Script | Purpose | Dependencies |
|--------|---------|--------------|
| [docker-build](./docker-build/) | Build and push Docker images | None |
| [docker-deploy](./docker-deploy/) | Deploy services to a remote server (local or remote compose source) | None |
| [cleaner](./cleaner/) | Safe Docker cleanup + periodic health monitoring | None |
| [nexus-image-retention](./nexus-image-retention/) | Keep only latest internal service image versions in Nexus | None |
| [nexus-package-retention](./nexus-package-retention/) | Retain old NuGet/npm proxy cache components through Nexus API | curl, jq |
| [nexus-mirror](./nexus-mirror/) | Mirror infra images into Nexus | None |
| [catalog-cdc-test-available](./catalog-cdc-test-available/) | Run reusable CDC test for product available transition (0 -> +3 stock) | None |

Native Windows PowerShell equivalents are included beside the Bash scripts:
`catalog-cdc-test-available/available.ps1`.
| [otp-reader](./otp-reader/) | Read OTP codes from Redis | None |
| [verify-user](./verify-user/) | Complete OTP authentication flow | otp-reader |
| [device-register](./device-register/) | Register devices with Sepidar | verify-user |
| [push](./push/) | Push Notification test scripts | verify-user |

## 🔗 Dependency Chain

```
┌─────────────────┐
│  docker-build   │  (standalone)
└─────────────────┘

┌─────────────────┐
│ docker-deploy   │  (standalone)
└─────────────────┘

┌─────────────────┐
│     cleaner     │  (standalone)
└─────────────────┘

┌──────────────────────────┐
│ nexus-image-retention    │  (standalone)
└──────────────────────────┘

┌─────────────────┐
│   otp-reader    │  (base script)
└────────┬────────┘
         │
         ▼
┌─────────────────┐
│   verify-user   │  (uses otp-reader)
└────────┬────────┘
         │
         ▼
┌─────────────────┐
│      push       │  (uses verify-user)
└─────────────────┘
         │
         ▼
┌─────────────────┐
│ device-register │  (uses verify-user)
└─────────────────┘
```

## 🚀 Quick Start

### 1. Docker Build
```bash
cd docker-build
./build.sh                    # Interactive mode
./build.sh --all              # Build all services
./build.sh IdentityService    # Build specific service
```

### 2. Docker Deploy
```bash
cd docker-deploy
./deploy.sh --all             # Deploy all services (interactive mode)
./deploy.sh --all --local     # Sync local compose files and deploy on server
./deploy.sh --all --remote    # Deploy using remote compose files on server
./deploy.sh catalog-service   # Deploy specific service
```

### 3. Read OTP Code
```bash
cd otp-reader
./read.sh 09123456789         # Read OTP for phone
./read.sh 09123456789 --quiet # For piping to other scripts
```

### 4. Cleaner (Server)
```bash
cd cleaner
./cleaner.sh once
./cleaner.sh start --interval 1800
./cleaner.sh status
./cleaner.sh stop
./remote-cleaner.sh status     # Run from local, execute on server
```

### 5. User Verification
```bash
cd verify-user
./verify.sh 09123456789       # Full auth flow
./verify.sh 09123456789 -j    # JSON output for scripting
```

### 6. Nexus Image Retention
```bash
cd nexus-image-retention
./nexus-image-retention.sh --dry-run
./nexus-image-retention.sh --all-internal --keep 2 -y
```

### 7. Device Registration
```bash
cd device-register
./register.sh -P 09123456789  # Auto-login and register
./register.sh -t <TOKEN>      # Use existing token
```

### 8. Push Test (SuperAdmin)
```bash
cd push
./send-test-superadmin.sh
```

## 📋 Prerequisites

### System Requirements
- macOS or Linux
- Bash 4.0+
- curl
- jq

### For OTP Scripts
- Python 3.6+
- `cryptography` library
- SSH access to server

```bash
# Install Python dependency
pip3 install cryptography
```

### For Docker Scripts
- Docker Engine 20.10+
- Docker Compose v2

## 🔧 Configuration

Default server configuration:

| Setting | Value |
|---------|-------|
| Server | `198.51.100.155` |
| Identity Port | `5270` |
| Sepidar Port | `5090` |
| Redis Port | `6379` |

All scripts support `-s` or `--server` to override defaults.

## 📖 Usage Patterns

### Pattern 1: Full Authentication Chain
```bash
# Complete flow: OTP → Verify → Register
cd scripts/device-register
./register.sh -P 09123456789 -v
```

### Pattern 2: Scripted Token Extraction
```bash
# Get JWT token for other API calls
cd scripts/verify-user
TOKEN=$(./verify.sh 09123456789 --json | jq -r '.accessToken')

# Use token elsewhere
curl -H "Authorization: Bearer <REDACTED_TOKEN>" http://server/api/endpoint
```

### Pattern 3: CI/CD Docker Builds
```bash
# Build and push all services
cd scripts/docker-build
./build.sh --all --push --tag v1.0.0
```

## 📂 Directory Structure

```
scripts/
├── README.md              # This file
├── docker-build/
│   ├── build.sh           # Docker build script
│   └── README.md          # Documentation
├── otp-reader/
│   ├── read.sh            # OTP reading script
│   └── README.md          # Documentation
├── verify-user/
│   ├── verify.sh          # User verification script
│   └── README.md          # Documentation
└── device-register/
    ├── register.sh        # Device registration script
    └── README.md          # Documentation
```

## 🔒 Security Notes

- **Never commit tokens** to version control
- SSH keys should have restricted permissions (`chmod 600`)
- Use environment variables for sensitive configuration
- Redis and encryption credentials are stored in environment

## 🐛 Troubleshooting

### Common Issues

| Issue | Solution |
|-------|----------|
| Permission denied | Run `chmod +x script.sh` |
| Python module not found | Run `pip3 install cryptography` |
| SSH connection failed | Check SSH key and server access |
| 401 Unauthorized | Token expired, re-authenticate |
| jq not found | Install jq: `brew install jq` |

### Debug Mode

Most scripts support verbose mode:
```bash
./script.sh --verbose  # or -v
```

## 📝 Contributing

1. Each script must be in its own folder
2. Include a comprehensive README.md
3. All scripts must be in English
4. Support common flags: `-h`, `-v`, `-s`
5. Use consistent output formatting

## 📜 License

MIT License - See [LICENSE](../LICENSE) for details.

## Specs

- Global scripts specs: `scripts/docs/specs/`
- Keep script behavior, flags, and acceptance aligned with these specs.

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
