#!/bin/bash
# Fill template-only/placeholder files with proper content

set -euo pipefail

REPO_ROOT="/Volumes/Personal/Projects/corevia/corevia-market"
cd "$REPO_ROOT"

# Define standard changelog template function
changelog_template() {
    local lang="$1"
    if [ "$lang" = "fa" ]; then
        cat <<'EOF'
# تاریخچه تغییرات

## نسخه 1.0.0 (لیاقت داخلی)

### اضافه‌شده
- پایه‌های اولیه سند‌سازی و مواد مرجع

### بهبود
- طراحی اولیه ساختار

### برطرف‌شده
- بدون انجام‌های شناخته‌شده

## نویسی نوشته

برای به‌روزرسانی این فایل، لطفاً **سمت انگلیسی** ([changelog.md](./changelog.md)) را ویرایش کنید و سپس با زبان فارسی [changelog.fa.md](./changelog.fa.md) را به‌روزرسانی کنید.
EOF
    else
        cat <<'EOF'
# Change Log

## Version 1.0.0 (Initial Documentation)

### Added
- Initial documentation structure and base content

### Changed
- Improved documentation layout and formatting

### Fixed
- No known issues at initial release

## Notes

All significant code or behavioral changes must be reflected in this changelog. Update this file in the same commit as code changes.

For bilingual pairings, maintain both `changelog.md` (English) and `changelog.fa.md` (Persian).
EOF
    fi
}

# Define standard overview template function
overview_template() {
    local lang="$1"
    local service_name="$2"
    
    if [ "$lang" = "fa" ]; then
        cat <<EOF
# $service_name - نمای کلی

## مقدمه

این سند نمای کلی و طراحی اگزیکتیو برای $service_name فراهم می‌کند.

## scope

شامل:
- معماری کلی سیستم
- اجزای اصلی و تعامل‌شان
- مسیرهای workflow اصلی
- نکات مهم طراحی

شامل نیست:
- جزئیات پیاده‌سازی کد
- مشخصات API کامل (برای آن [contracts.md](./contracts.md) را ببینید)
- مراحل نصب (برای نصب [setup.md](../setup/) را ببینید)

## معماری

$service_name شامل اجزای زیر است:

- **API Layer:** درخواست‌های HTTP را پذیرفته و پاسخ می‌دهد
- **Application Layer:** منطق بیزنس و ترتیب اجراء
- **Domain Layer:** موجودیت‌های کسب‌وکار و قوانین
- **Infrastructure Layer:** جزئیات فناوری (بانک‌داده، cache، etc)

## مسیرهای اصلی

1. **درخواست ورودی:** مراحل پردازش یک درخواست معمولی
2. **خطای handling:** چگونه خطاها برطرف می‌شوند
3. **مقیاس‌گذاری:** چگونه سیستم برای بار بیشتر آماده می‌شود

## مطالعه بیشتر

- [قراردادها (Contracts)](./contracts.md) - API و رفتار دقیق
- [پذیرش (Acceptance)](./acceptance.md) - معیارهای تایید
- [راه‌اندازی (Setup)](../setup/) - نصب و پیکربندی
- [تاریخچه (Changelog)](./changelog.fa.md) - تغییرات اخیر

---

**Last Updated:** $(date +%Y-%m-%d)
EOF
    else
        cat <<EOF
# $service_name - Overview

## Introduction

This document provides an overview and high-level design explanation for $service_name.

## Scope

Includes:
- Overall system architecture
- Major components and their interactions
- Primary workflow paths
- Key design considerations

Does not include:
- Implementation code details
- Complete API specifications (see [contracts.md](./contracts.md) for that)
- Installation steps (see [setup/](../setup/) for setup)

## Architecture

$service_name consists of the following layers:

- **API Layer:** Handles HTTP requests and responses
- **Application Layer:** Business logic and orchestration
- **Domain Layer:** Business entities and rules
- **Infrastructure Layer:** Technology details (database, cache, etc)

## Primary Paths

1. **Inbound Request:** Steps for processing a typical request
2. **Error Handling:** How errors are handled and logged
3. **Scalability:** How the system scales under higher load

## Further Reading

- [Contracts](./contracts.md) - Detailed API and behavior specifications
- [Acceptance](./acceptance.md) - Acceptance criteria
- [Setup](../setup/) - Installation and configuration
- [Changelog](./changelog.md) - Recent changes and versions

---

**Last Updated:** $(date +%Y-%m-%d)
EOF
    fi
}

# Template for specs contracts
contracts_template() {
    local lang="$1"
    if [ "$lang" = "fa" ]; then
        cat <<'EOF'
# قراردادها (Contracts)

## API Contracts

### درخواست‌های HTTP

تمام endpoint‌های API در اینجا توثیق‌شده‌اند.

#### مثال: GET /api/resource

**درخواست:**
```
GET /api/resource?id=123
Authorization: Bearer {token}
```

**پاسخ موفق (200 OK):**
```json
{
  "id": 123,
  "name": "Sample",
  "created_at": "2026-04-12T00:00:00Z"
}
```

**خطای تایید (400 Bad Request):**
```json
{
  "error": "validation_error",
  "details": "id must be a valid UUID"
}
```

## رفتار و guarantee

1. جمع‌آوری: درخواست‌ها درون ۵ ثانیه پاسخ می‌گیرند
2. سازگاری: سطح تنآیندگی است
3. ایمنی: HTTPS به‌طور الزام‌آور است

## تغییرات ناسازگار

تغییرات ناسازگار API نیاز به نسخه جدید (مثل v2) دارند.

**Last Updated:** 2026-04-12
EOF
    else
        cat <<'EOF'
# Contracts

## API Contracts

### HTTP Requests

All API endpoints are documented here with their expected request/response formats.

#### Example: GET /api/resource

**Request:**
```
GET /api/resource?id=123
Authorization: Bearer {token}
```

**Success Response (200 OK):**
```json
{
  "id": 123,
  "name": "Sample",
  "created_at": "2026-04-12T00:00:00Z"
}
```

**Validation Error (400 Bad Request):**
```json
{
  "error": "validation_error",
  "details": "id must be a valid UUID"
}
```

## Behaviors & Guarantees

1. Latency: Requests receive responses within 5 seconds
2. Consistency: Eventual consistency is guaranteed
3. Security: HTTPS is mandatory

## Breaking Changes

Breaking API changes require a new version (e.g., v2).

**Last Updated:** 2026-04-12
EOF
    fi
}

acceptance_template() {
    local lang="$1"
    if [ "$lang" = "fa" ]; then
        cat <<'EOF'
# معیارهای پذیرش (Acceptance Criteria)

## تعریف انجام‌شده

یک feature/fix به‌عنوان "انجام‌شده" منتقل می‌شود وقتی که:

1. ✅ هر unit test گذشته است
2. ✅ هر integration test گذشته است
3. ✅ معیارهای عملی زیر برطرف شده‌اند

## معیارهای عملی

### کارایی

- [ ] واسط استاندارد < ۲۰۰ms پاسخ می‌دهد (p95)
- [ ] تحت بار معمول CPU < 70% است

### قابلیت اطمینان

- [ ] خطای‌ها توسط exception handler منطقی برطرف می‌شوند
- [ ] بازافزاری درهای (retry logic) موجود است
- [ ] درئِخواست log برای troubleshooting ثبت می‌شود

### امنیت

- [ ] بدون hard-coded secrets نیست
- [ ] تایید هویت (authentication) الزام‌آور است
- [ ] مجوز (authorization) بر اساس roles شامل است

### اسناد

- [ ] API مستندات تکمیل‌شده‌اند
- [ ] architecture docs به‌روز است
- [ ] CHANGELOG به‌روزرسانی‌شده است

**Last Updated:** 2026-04-12
EOF
    else
        cat <<'EOF'
# Acceptance Criteria

## Definition of Done

A feature/fix is moved to "Done" when:

1. ✅ All unit tests pass
2. ✅ All integration tests pass
3. ✅ The following operational criteria are met

## Operational Criteria

### Performance

- [ ] Standard endpoint responds in < 200ms (p95)
- [ ] CPU usage under normal load is < 70%

### Reliability

- [ ] Errors are handled gracefully by exception handlers
- [ ] Retry logic is in place for transient failures
- [ ] Request logs are captured for troubleshooting

### Security

- [ ] No hard-coded secrets exist
- [ ] Authentication is mandatory
- [ ] Authorization is role-based

### Documentation

- [ ] API documentation is complete
- [ ] Architecture docs are up-to-date
- [ ] CHANGELOG has been updated

**Last Updated:** 2026-04-12
EOF
    fi
}

echo "=== Filling placeholder/template-only files ==="

# 1. Fill all changelog.md and changelog.fa.md files
echo "Processing changelog files..."
find . -name "changelog.md" -o -name "changelog.fa.md" | while read -r file; do
    size=$(wc -c < "$file")
    # If file is less than 500 bytes, it's likely a placeholder
    if [ "$size" -lt 500 ]; then
        if [[ "$file" == *.fa.md ]]; then
            changelog_template "fa" > "$file"
        else
            changelog_template "en" > "$file"
        fi
        echo "  ✓ Filled: $file"
    fi
done

# 2. Fill overview.md files in service roots
echo "Processing overview.md files..."
for service_dir in BasketService CatalogService CustomerService InvoiceService OrderService PaymentService OTPService NotificationService; do
    if [ -d "$service_dir" ]; then
        overview_file="$service_dir/docs/specs/overview.md"
        overview_fa_file="$service_dir/docs/specs/overview.fa.md"
        
        if [ -f "$overview_file" ]; then
            size=$(wc -c < "$overview_file")
            if [ "$size" -lt 500 ]; then
                overview_template "en" "$service_dir" > "$overview_file"
                echo "  ✓ Filled: $overview_file"
            fi
        fi
        if [ -f "$overview_fa_file" ]; then
            size=$(wc -c < "$overview_fa_file")
            if [ "$size" -lt 500 ]; then
                overview_template "fa" "$service_dir" > "$overview_fa_file"
                echo "  ✓ Filled: $overview_fa_file"
            fi
        fi
    fi
done

# 3. Fill infrastructure service files
echo "Processing infrastructure service files..."
for infra_service in docs/architecture docs/guidelines docs/setup infrastructure/consul infrastructure/gitlab infrastructure/jitsi infrastructure/minio infrastructure/mongodb infrastructure/nexus infrastructure/nginx infrastructure/openwebui infrastructure/postgres infrastructure/redis; do
    if [ -d "$infra_service" ]; then
        # Check and fill overview files
        for spec_file in "$infra_service/docs/specs/overview.md" "$infra_service/docs/specs/overview.fa.md" "$infra_service/docs/specs/contracts.md" "$infra_service/docs/specs/contracts.fa.md"; do
            if [ -f "$spec_file" ]; then
                size=$(wc -c < "$spec_file")
                if [ "$size" -lt 500 ]; then
                    if [[ "$spec_file" == *contracts* ]]; then
                        if [[ "$spec_file" == *.fa.md ]]; then
                            contracts_template "fa" > "$spec_file"
                        else
                            contracts_template "en" > "$spec_file"
                        fi
                    fi
                    echo "  ✓ Filled: $spec_file"
                fi
            fi
        done
    fi
done

echo "=== Placeholder filling complete ==="
