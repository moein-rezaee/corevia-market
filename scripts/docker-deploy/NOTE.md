[فارسی](./NOTE.fa.md)

# ✅ Bash 5 Installed Successfully!


This script requires **Bash 4.0+** for associative arrays support.

## macOS Users - SOLUTION

✅ **Bash 5.3.9 is now installed via Homebrew!**

macOS ships with Bash 3.2 by default. You installed Bash 5+ successfully.

### How to Use the Script

**Option 1: Run with explicit path (Recommended)**
```bash
/opt/homebrew/bin/bash ./deploy.sh --help
/opt/homebrew/bin/bash ./deploy.sh --all --local
/opt/homebrew/bin/bash ./deploy.sh catalog-service basket-service order-service
```

**Option 2: Create an alias (Convenient for daily use)**
```bash
# Add to your ~/.zshrc or ~/.bashrc
alias deploy='/opt/homebrew/bin/bash /Volumes/Personal/Projects/corevia/corevia-market/scripts/docker-deploy/deploy.sh'

# Reload shell
source ~/.zshrc

# Then use simply:
deploy --all --local
deploy catalog-service basket-service order-service
deploy --list
```

**Option 3: Change script shebang (Permanent fix)**
```bash
# Edit first line of deploy.sh from:
#!/bin/bash

# To:
#!/opt/homebrew/bin/bash

# Then run normally:
./deploy.sh --all
```

**Option 4: Change default shell (System-wide, optional)**
```bash
# Add to allowed shells
sudo bash -c 'echo /opt/homebrew/bin/bash >> /etc/shells'

# Change your default shell
chsh -s /opt/homebrew/bin/bash

# Restart terminal, then:
./deploy.sh --all
```

## Verify Bash Version

```bash
/opt/homebrew/bin/bash --version
# Should show: GNU bash, version 5.3.9

bash --version
# Still shows 3.2.57 (system default, unchanged)
```

## Quick Start Examples

```bash
cd scripts/docker-deploy

# Using explicit path (works immediately, no setup needed)
/opt/homebrew/bin/bash ./deploy.sh --list

# Dry-run deployment
/opt/homebrew/bin/bash ./deploy.sh --local --dry-run catalog-service

# Or add alias for convenience:
echo "alias deploy='/opt/homebrew/bin/bash $(pwd)/deploy.sh'" >> ~/.zshrc
source ~/.zshrc

# Then use easily:
deploy --help
deploy --all --local
```

---

**Recommended:** Use **Option 1** (explicit path) or **Option 2** (alias) for maximum compatibility.

This allows you to use the script immediately without modifying system defaults or the script itself.
