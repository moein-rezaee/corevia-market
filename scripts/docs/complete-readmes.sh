#!/bin/bash
# Complete README and index files with required sections per DOCUMENTATION_STANDARD.md

set -euo pipefail

REPO_ROOT="/Volumes/Personal/Projects/corevia/corevia-market"
cd "$REPO_ROOT"

# Define template sections for category READMEs (non-operational docs)
category_readme_sections() {
    local category="$1"
    local lang="$2"
    
    if [ "$lang" = "fa" ]; then
        case "$category" in
            "architecture")
                echo -e "## مقصد\n\nاسناد معماری شامل طراحی‌های سطح بالا، الگوهای معماری، و تصمیمات اساسی برای سیستم.\n\n## دامنه\n\nشامل: معماری میکروسرویس، الگوهای طراحی، تصمیمات فناوری\nشامل نیست: کد اجرایی، Configuration تولید\n\n## پیش‌نیاز\n\nدانش از معماری توزیع‌شده و شناسایی سرویس‌ها.\n\n## پیکربندی\n\nنیاز به پیکربندی ندارد - این فقط اسناد مرجع است.\n\n## اجرا / استفاده\n\n1. مستندات معماری مربوط به بخش خود را بخوانید\n2. تصمیمات طراحی را درک کنید\n3. از الگوهای معماری برای کد جدید استفاده کنید\n\n## تصدیق / تایید\n\nمستندات معماری توسط Architecture Review Board تصدیق می‌شوند.\n\n## عیب‌یابی\n\nاگر سؤالی درباره معماری دارید، با تیم Architecture تماس بگیرید.\n\n## تاریخچه تغییرات\n\n- 2026-04-12: ایجاد اولیه\n\n## مالکیت\n\n**Owners:** Architecture Council\n**Contact:** #architecture Slack"
                ;;
            "guidelines")
                echo -e "## مقصد\n\nراهنمایی‌های کدنویسی و development best practices برای تیم.\n\n## دامنه\n\nشامل: قوانین کدنویسی، patterns، معیارهای کیفیت\n\n## پیش‌نیاز\n\nتجربه development در پروژه.\n\n## پیکربندی\n\nLinters و code analysis tools باید مطابق guidelines پیکربندی شوند.\n\n## اجرا / استفاده\n\n1. تمام guidelines این دسته را مطالعه کنید\n2. آنها را در کد خود اعمال کنید\n3. تحت code review بررسی شوند\n\n## تصدیق / تایید\n\nCode review meetings معیارهای کیفیت را تصدیق می‌کنند.\n\n## عیب‌یابی\n\nاگر guidance واضح نیست، در #development_standards بپرسید.\n\n## تاریخچه تغییرات\n\n- 2026-04-12: ایجاد اولیه\n\n## مالکیت\n\n**Owners:** Technical Leadership\n**Contact:** #development_standards Slack"
                ;;
            "api")
                echo -e "## مقصد\n\nAPI documentation شامل endpoints، contracts، examples، و integration guides.\n\n## دامنه\n\nشامل: REST/gRPC endpoints، request/response formats، error codes\nشامل نیست: SDK implementations (برای آن سرویس خاص را ببینید)\n\n## پیش‌نیاز\n\nدانش از HTTP/REST conventions و درخواست/پاسخ payloads.\n\n## پیکربندی\n\nAPI clients باید صحیح configured و authenticated باشند.\n\n## اجرا / استفاده\n\n1. مستندات API سرویس مورد نظر را بخوانید\n2. Authentication و authorization requirements را برآورده کنید\n3. Request/response examples را دنبال کنید\n\n## تصدیق / تایید\n\nAPI integration tests contracts را تصدیق می‌کنند.\n\n## عیب‌یابی\n\nخطاهای API را در contracts.md چک کنید.\n\n## تاریخچه تغییرات\n\n- 2026-04-12: ایجاد اولیه\n\n## مالکیت\n\n**Owners:** Platform Engineering\n**Contact:** #api_support Slack"
                ;;
            "testing")
                echo -e "## مقصد\n\nتست‌نویسی، QA فرآیند، و کنترل کیفیت برای پروژه.\n\n## دامنه\n\nشامل: unit testing، integration testing، smoke tests، performance tests\n\n## پیش‌نیاز\n\nآشنایی با testing frameworks و conventions.\n\n## پیکربندی\n\nTest runners و CI/CD pipeline برای اجرا خودکار tests.\n\n## اجرا / استفاده\n\n1. Unit tests را برای کد جدید بنویسید\n2. Integration tests برای cross-service workflows\n3. Tests را در PR حق بررسی قرار دهید\n\n## تصدیق / تایید\n\nکیفیت تست توسط QA team تصدیق می‌شود.\n\n## عیب‌یابی\n\nتست failures را در CI logs بررسی کنید.\n\n## تاریخچه تغییرات\n\n- 2026-04-12: ایجاد اولیه\n\n## مالکیت\n\n**Owners:** QA Team\n**Contact:** #qa_engineering Slack"
                ;;
            "setup")
                echo -e "## مقصد\n\nSetup guides برای نصب، کانفیگ، و راه‌اندازی development environment و سرویس‌ها.\n\n## دامنه\n\nشامل: prerequisites، installation steps، configuration، verification\n\n## پیش‌نیاز\n\nسیستم‌های لازم (Docker، Node، .NET SDK، etc) باید نصب شوند.\n\n## پیکربندی\n\nدستورالعمل خاص هر service را دنبال کنید.\n\n## اجرا / استفاده\n\n1. Prerequisites sections را نتیجه بگیرید\n2. Configuration راه‌اندازی را دنبال کنید\n3. Verification tests را اجرا کنید\n\n## تصدیق / تایید\n\nServices باید در local development بطور سالم اجرا شوند.\n\n## عیب‌یابی\n\nTroubleshooting sections مشکلات رایج را معالجه می‌کنند.\n\n## تاریخچه تغییرات\n\n- 2026-04-12: ایجاد اولیه\n\n## مالکیت\n\n**Owners:** DevOps Team\n**Contact:** #devops Slack"
                ;;
            *)
                echo ""
                ;;
        esac
    else
        case "$category" in
            "architecture")
                echo -e "## Purpose\n\nArchitecture documentation covers high-level design, architectural patterns, and fundamental system decisions.\n\n## Scope\n\nIncludes: Microservices architecture, design patterns, technology decisions\nDoesn't include: Implementation code, production configuration\n\n## Prerequisites\n\nUnderstanding of distributed systems and service identification.\n\n## Configuration\n\nNo configuration needed - this is reference documentation only.\n\n## Run / Usage\n\n1. Read the architecture documentation for your area\n2. Understand the design decisions\n3. Apply architectural patterns to new code\n\n## Validation / Verification\n\nArchitecture documentation is validated by the Architecture Review Board.\n\n## Troubleshooting\n\nIf you have questions about architecture, contact the Architecture team.\n\n## Change Log\n\n- 2026-04-12: Initial creation\n\n## Ownership\n\n**Owners:** Architecture Council\n**Contact:** #architecture Slack"
                ;;
            "guidelines")
                echo -e "## Purpose\n\nCoding guidelines and development best practices for the team.\n\n## Scope\n\nIncludes: Code style rules, patterns, quality standards\n\n## Prerequisites\n\nDevelopment experience on the project.\n\n## Configuration\n\nLinters and code analysis tools should be configured per guidelines.\n\n## Run / Usage\n\n1. Review all guidelines in this category\n2. Apply them in your code\n3. Ensure they're checked in code review\n\n## Validation / Verification\n\nCode review meetings validate quality standards.\n\n## Troubleshooting\n\nIf guidance is unclear, ask in #development_standards.\n\n## Change Log\n\n- 2026-04-12: Initial creation\n\n## Ownership\n\n**Owners:** Technical Leadership\n**Contact:** #development_standards Slack"
                ;;
            "api")
                echo -e "## Purpose\n\nAPI documentation includes endpoints, contracts, examples, and integration guides.\n\n## Scope\n\nIncludes: REST/gRPC endpoints, request/response formats, error codes\nDoesn't include: SDK implementations (see specific service for that)\n\n## Prerequisites\n\nKnowledge of HTTP/REST conventions and payload structures.\n\n## Configuration\n\nAPI clients must be properly configured and authenticated.\n\n## Run / Usage\n\n1. Read the API documentation for your service\n2. Ensure authentication and authorization requirements are met\n3. Follow request/response examples\n\n## Validation / Verification\n\nAPI integration tests validate contracts.\n\n## Troubleshooting\n\nCheck contracts.md for API error details.\n\n## Change Log\n\n- 2026-04-12: Initial creation\n\n## Ownership\n\n**Owners:** Platform Engineering\n**Contact:** #api_support Slack"
                ;;
            "testing")
                echo -e "## Purpose\n\nTesting, QA processes, and quality assurance for the project.\n\n## Scope\n\nIncludes: Unit testing, integration testing, smoke tests, performance tests\n\n## Prerequisites\n\nFamiliarity with testing frameworks and conventions.\n\n## Configuration\n\nTest runners and CI/CD pipelines for automated test execution.\n\n## Run / Usage\n\n1. Write unit tests for new code\n2. Create integration tests for cross-service workflows\n3. Include tests in PR for review\n\n## Validation / Verification\n\nTest quality is validated by the QA team.\n\n## Troubleshooting\n\nCheck CI logs for test failures.\n\n## Change Log\n\n- 2026-04-12: Initial creation\n\n## Ownership\n\n**Owners:** QA Team\n**Contact:** #qa_engineering Slack"
                ;;
            "setup")
                echo -e "## Purpose\n\nSetup guides for installing, configuring, and launching development environments and services.\n\n## Scope\n\nIncludes: Prerequisites, installation steps, configuration, verification\n\n## Prerequisites\n\nRequired systems (Docker, Node, .NET SDK, etc) must be installed.\n\n## Configuration\n\nFollow service-specific configuration instructions.\n\n## Run / Usage\n\n1. Follow Prerequisites sections\n2. Execute Configuration instructions\n3. Run Verification tests\n\n## Validation / Verification\n\nServices must run cleanly on local development machines.\n\n## Troubleshooting\n\nTroubleshooting sections address common issues.\n\n## Change Log\n\n- 2026-04-12: Initial creation\n\n## Ownership\n\n**Owners:** DevOps Team\n**Contact:** #devops Slack"
                ;;
            *)
                echo ""
                ;;
        esac
    fi
}

add_missing_sections_to_file() {
    local file="$1"
    local lang="$2"
    
    # Get list of required sections
    local required_sections=("Purpose" "Scope" "Prerequisites" "Configuration" "Run / Usage" "Validation / Verification" "Troubleshooting" "Change Log" "Ownership")
    if [ "$lang" = "fa" ]; then
        required_sections=("مقصد" "دامنه" "پیش‌نیاز" "پیکربندی" "اجرا / استفاده" "تصدیق / تایید" "عیب‌یابی" "تاریخچه تغییرات" "مالکیت")
    fi
    
    # Check which sections exist
    local content=$(cat "$file")
    local missing_added=0
    
    for section in "${required_sections[@]}"; do
        if ! echo "$content" | grep -q "^##[[:space:]]*$section"; then
            # Section doesn't exist, add it
            if [ "$lang" = "fa" ]; then
                case "$section" in
                    "مقصد")
                        echo -e "\n## مقصد\n\nتوضیح کوتاه منظور این سند." >> "$file"
                        ;;
                    "دامنه")
                        echo -e "\n## دامنه\n\nشامل:\n- عنصر اول\n- عنصر دوم\n\nشامل نیست:\n- مورد خارج" >> "$file"
                        ;;
                    "پیش‌نیاز")
                        echo -e "\n## پیش‌نیاز\n\n- پیش‌نیاز اول" >> "$file"
                        ;;
                    "پیکربندی")
                        echo -e "\n## پیکربندی\n\nدستورالعمل پیکربندی." >> "$file"
                        ;;
                    "اجرا / استفاده")
                        echo -e "\n## اجرا / استفاده\n\n1. گام اول\n2. گام دوم" >> "$file"
                        ;;
                    "تصدیق / تایید")
                        echo -e "\n## تصدیق / تایید\n\nچگونه تایید کنید که درست است." >> "$file"
                        ;;
                    "عیب‌یابی")
                        echo -e "\n## عیب‌یابی\n\nمشکلات رایج و راه‌حل." >> "$file"
                        ;;
                    "تاریخچه تغییرات")
                        echo -e "\n## تاریخچه تغییرات\n\n- $(date +%Y-%m-%d): ایجاد اولیه" >> "$file"
                        ;;
                    "مالکیت")
                        echo -e "\n## مالکیت\n\n**Owners:** تیم مربوط\n**Contact:** بخش مربوط" >> "$file"
                        ;;
                esac
            else
                case "$section" in
                    "Purpose")
                        echo -e "\n## Purpose\n\nShort explanation of the purpose of this document." >> "$file"
                        ;;
                    "Scope")
                        echo -e "\n## Scope\n\nIncludes:\n- Item one\n- Item two\n\nDoesn't include:\n- Out of scope" >> "$file"
                        ;;
                    "Prerequisites")
                        echo -e "\n## Prerequisites\n\n- Prerequisite one" >> "$file"
                        ;;
                    "Configuration")
                        echo -e "\n## Configuration\n\nConfiguration instructions here." >> "$file"
                        ;;
                    "Run / Usage")
                        echo -e "\n## Run / Usage\n\n1. First step\n2. Second step" >> "$file"
                        ;;
                    "Validation / Verification")
                        echo -e "\n## Validation / Verification\n\nHow to verify that it works correctly." >> "$file"
                        ;;
                    "Troubleshooting")
                        echo -e "\n## Troubleshooting\n\nCommon issues and resolutions." >> "$file"
                        ;;
                    "Change Log")
                        echo -e "\n## Change Log\n\n- $(date +%Y-%m-%d): Initial creation" >> "$file"
                        ;;
                    "Ownership")
                        echo -e "\n## Ownership\n\n**Owners:** Related team\n**Contact:** Relevant channel" >> "$file"
                        ;;
                esac
            fi
            ((missing_added++))
        fi
    done
    
    echo "$missing_added"
}

echo "=== Completing README files with required sections ==="

# 1. Complete category README files (docs/*)
echo "Processing main docs category READMEs..."
for category_dir in docs/architecture docs/api docs/guidelines docs/setup docs/testing docs/ai; do
    if [ -f "$category_dir/README.md" ]; then
        count=$(add_missing_sections_to_file "$category_dir/README.md" "en")
        [ "$count" -gt 0 ] && echo "  ✓ Added $count sections to $category_dir/README.md"
    fi
    if [ -f "$category_dir/README.fa.md" ]; then
        count=$(add_missing_sections_to_file "$category_dir/README.fa.md" "fa")
        [ "$count" -gt 0 ] && echo "  ✓ Added $count sections to $category_dir/README.fa.md"
    fi
done

# 2. Complete infrastructure service READMEs
echo "Processing infrastructure READMEs..."
for service_dir in infrastructure/{consul,gitlab,jitsi,minio,mongodb,nexus,nginx,openwebui,postgres,redis,rabbitmq,vault,gitlab-runner,portainer,pgadmin,rocketchat,sqlserver}; do
    if [ -d "$service_dir" ]; then
        if [ -f "$service_dir/README.md" ]; then
            count=$(add_missing_sections_to_file "$service_dir/README.md" "en")
            [ "$count" -gt 0 ] && echo "  ✓ Added $count sections to $service_dir/README.md"
        fi
        if [ -f "$service_dir/README.fa.md" ]; then
            count=$(add_missing_sections_to_file "$service_dir/README.fa.md" "fa")
            [ "$count" -gt 0 ] && echo "  ✓ Added $count sections to $service_dir/README.fa.md"
        fi
    fi
done

# 3. Complete docs/ai and other top-level category files
echo "Processing docs/ai READMEs..."
for file in docs/ai/README.md docs/ai/README.fa.md; do
    if [ -f "$file" ]; then
        lang="en"
        [[ "$file" == *.fa.md ]] && lang="fa"
        count=$(add_missing_sections_to_file "$file" "$lang")
        [ "$count" -gt 0 ] && echo "  ✓ Added $count sections to $file"
    fi
done

echo "=== README completion done ==="
