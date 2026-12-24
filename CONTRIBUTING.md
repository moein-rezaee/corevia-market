[فارسی](./CONTRIBUTING.fa.md)

# Contributing to OnlineShop

Last Updated: 2026-04-12
Owner: Platform Engineering
Status: Active
Version: 1.0.0

## Purpose
This guide explains the contribution process, including mandatory version bump and documentation update requirements.

## Prerequisites
- Git configured locally
- Git hooks installed: `bash scripts/setup-git-hooks.sh`
- Familiarity with the project structure

## Contribution Workflow

### Step 1: Create Feature Branch
```bash
git checkout -b feature/your-feature
```

### Step 2: Make Code Changes
Edit code files (.cs, .ts, .vue, etc.)

### Step 3: Update Version (MANDATORY)
If you changed code, you MUST bump the version:

**For Backend Services** (.csproj):
```xml
<PropertyGroup>
  <Version>1.2.3</Version>  ← Bump this
</PropertyGroup>
```

**For Frontend** (package.json):
```json
{
  "version": "1.2.3"  ← Bump this
}
```

**For Environment** (.env):
```
SERVICENAME_APP_VERSION=1.2.3  ← Bump this
```

Use [Semantic Versioning](https://semver.org):
- **MAJOR.MINOR.PATCH**
- Breaking change → MAJOR++
- New feature → MINOR++
- Bug fix → PATCH++

### Step 4: Update Documentation (MANDATORY)
For every code change, you MUST update relevant documentation:

**Which Docs to Update:**
| Changed | Update |
|---------|--------|
| `.cs` file | Service README + `/docs/specs/` |
| `.ts`, `.vue` file | `/../corevia-nikplus-ui/docs/` |
| `docker-compose.yml` | `/infrastructure/docs/` |
| `.gitlab-ci.yml` | `/docs/guidelines/` + AGENTS.md |
| `*.sql` migration | Service README + specs |

**Documentation Standard:**
- See: [docs/standards/DOCUMENTATION_STANDARD.md](./docs/standards/DOCUMENTATION_STANDARD.md)
- Required sections: Purpose, Scope, Prerequisites, Configuration, Run/Usage, Validation, Troubleshooting, Changelog, Owner
- Metadata: Last Updated (ISO date), Owner, Status, Version

**Bilingual Requirement:**
- English: `name.md`
- Persian: `name.fa.md`
- Both files must have reciprocal links at the top

Example:
```markdown
[فارسی](<same-file>.fa.md)

# Title in English
...content...
```

and in .fa.md:
```markdown
[English](<same-file>.md)

# عنوان فارسی
...محتوا...
```

### Step 5: Commit with Pre-Commit Hook
```bash
git add .
git commit -m "docs: Update [service] documentation"
```

**Pre-Commit Hook Will Check:**
✓ Version bump (if code changed)
✓ Documentation update (if code changed)
✓ Bilingual pairs exist
✓ Metadata updated (Last Updated, Owner)

If checks fail, fix and retry.

**Commit Message Format:**
```
[type]: [subject]

[body explaining WHAT and WHY]

[footer with issues/breaking changes]
```

**Types:**
- `feat`: New feature
- `fix`: Bug fix
- `docs`: Documentation update
- `refactor`: Code refactoring
- `test`: Test additions
- `chore`: Build/config changes

### Step 6: Push and Create MR
```bash
git push -u origin feature/your-feature
```

Create Merge Request on GitLab.

### Step 7: CI/CD Validation
GitLab CI will automatically run:

**Stage 1: Validate**
- ✓ Version bump check
- ✓ Documentation update check
- ✓ Bilingual pair validation

**Stage 2: Docs**
- ✓ Documentation audit validation
- ✓ Documentation audit

**Stage 3: Merge-Check**
- ✓ Final validation summary

If any check fails, the MR cannot be merged.

### Step 8: Review and Merge
- Get code review approval
- All CI/CD checks pass
- Click "Merge" on GitLab

---

## FAQ

### Q: What if I only change documentation?
**A:** No version bump needed. CI/CD will recognize docs-only change.

### Q: Can I skip version bump?
**A:** No. Pre-commit hook requires it. If necessary, use `git commit --no-verify` (not recommended).

### Q: What if I can't write Persian (.fa.md)?
**A:** Document and request translation in PR description. CI will warn but may allow with `--no-verify` for urgent fixes.

### Q: How to fix failed CI/CD checks?
**A:** 
1. Check error message in CI/CD logs
2. Fix locally (version bump / docs)
3. Commit and push again
4. CI/CD runs automatically on new push

### Q: Where is the version defined?
**A:** Check which file you changed:
- Backend service → `<Service>/<Service>.Api/*.csproj`
- Frontend → `../corevia-nikplus-ui/package.json`
- Environment → `.env` or `.env.example`

### Q: Example of good commit?
```
feat: Add customer search endpoint

- New endpoint: POST /v1/api/Customer/Search
- Supports pagination and filtering
- Updated service specs with contract
- Added integration tests
- Bumped CustomerService version 1.2.0 → 1.3.0

Closes #456

Breaking Change: Changed /v1/api/Customer/List signature
```

### Q: What is bilingual pair?
**A:** Every significant doc must exist in both English and Persian:
- `MyGuide.md` (English)
- `MyGuide.fa.md` (Persian)
- Each links to the other at the top

---

## Pre-Commit Hook Installation

First time setup:
```bash
bash scripts/setup-git-hooks.sh
```

This installs:
- `pre-commit`: Enforces version bump and docs
- `prepare-commit-msg`: Provides commit template

---

## Support

- Issues: Create on GitLab
- Questions: Ask in #engineering Slack channel
- Standards: See [docs/standards/DOCUMENTATION_STANDARD.md](./docs/standards/DOCUMENTATION_STANDARD.md)

---

## Change Log
- 2026-04-12: Contributing guide created with version + docs enforcement

## Ownership
- Platform Engineering
- DevOps / CI/CD Team
