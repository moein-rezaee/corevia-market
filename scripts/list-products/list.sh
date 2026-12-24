#!/bin/bash

#===============================================================================
#  Product List Script - NikPlus
#===============================================================================
#
#  لیست کردن محصولات از سپیدار (CatalogService)
#  برای پیدا کردن محصولاتی که هم در ووکامرس و هم در سپیدار وجود دارند
#
#  Usage: ./list.sh [options]
#    -s, --server      Server IP (default: 198.51.100.155)
#    -p, --port        CatalogService port (default: 5267)
#    -n, --page-size   Number of products per page (default: 20)
#    -q, --query       Search by title
#    -c, --code        Search by code (SKU)
#    --json            Output as raw JSON
#    -h, --help        Show help
#
#===============================================================================

set -e

# ─────────────────────────────────────────────────────────────────────────────
# Colors and Icons
# ─────────────────────────────────────────────────────────────────────────────
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
PURPLE='\033[0;35m'
CYAN='\033[0;36m'
WHITE='\033[1;37m'
NC='\033[0m'
BOLD='\033[1m'

ICON_PRODUCT="📦"
ICON_CHECK="✅"
ICON_ERROR="❌"
ICON_SEARCH="🔍"
ICON_LIST="📋"

# ─────────────────────────────────────────────────────────────────────────────
# Default Settings
# ─────────────────────────────────────────────────────────────────────────────
DEFAULT_SERVER="198.51.100.155"
DEFAULT_CATALOG_PORT="5267"
PAGE_SIZE=20
PAGE_NUMBER=1
SEARCH_TITLE=""
SEARCH_CODE=""
JSON_OUTPUT=false

# ─────────────────────────────────────────────────────────────────────────────
# Parse Arguments
# ─────────────────────────────────────────────────────────────────────────────
while [[ $# -gt 0 ]]; do
    case $1 in
        -s|--server)
            DEFAULT_SERVER="$2"
            shift 2
            ;;
        -p|--port)
            DEFAULT_CATALOG_PORT="$2"
            shift 2
            ;;
        -n|--page-size)
            PAGE_SIZE="$2"
            shift 2
            ;;
        -q|--query)
            SEARCH_TITLE="$2"
            shift 2
            ;;
        -c|--code)
            SEARCH_CODE="$2"
            shift 2
            ;;
        --json)
            JSON_OUTPUT=true
            shift
            ;;
        -h|--help)
            echo "Usage: $0 [options]"
            echo ""
            echo "Options:"
            echo "  -s, --server      Server IP (default: $DEFAULT_SERVER)"
            echo "  -p, --port        CatalogService port (default: $DEFAULT_CATALOG_PORT)"
            echo "  -n, --page-size   Number of products (default: $PAGE_SIZE)"
            echo "  -q, --query       Search by title"
            echo "  -c, --code        Search by code (SKU)"
            echo "  --json            Output as raw JSON"
            echo "  -h, --help        Show this help"
            echo ""
            echo "Example:"
            echo "  $0 -n 50                  # List first 50 products"
            echo "  $0 -c 1001               # Find product by code"
            echo "  $0 -q شامپو              # Search by title"
            exit 0
            ;;
        *)
            echo "Unknown option: $1"
            exit 1
            ;;
    esac
done

CATALOG_URL="http://${DEFAULT_SERVER}:${DEFAULT_CATALOG_PORT}"

# ─────────────────────────────────────────────────────────────────────────────
# Helper Functions
# ─────────────────────────────────────────────────────────────────────────────
print_header() {
    echo ""
    echo -e "${PURPLE}╔══════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${PURPLE}║${NC}       ${ICON_PRODUCT} ${BOLD}${WHITE}Product List - Sepidar / CatalogService${NC}       ${PURPLE}║${NC}"
    echo -e "${PURPLE}╚══════════════════════════════════════════════════════════════╝${NC}"
    echo ""
}

print_info() {
    echo -e "${BLUE}ℹ️  $1${NC}"
}

print_error() {
    echo -e "${RED}${ICON_ERROR} $1${NC}"
}

print_success() {
    echo -e "${GREEN}${ICON_CHECK} $1${NC}"
}

# ─────────────────────────────────────────────────────────────────────────────
# Main Logic
# ─────────────────────────────────────────────────────────────────────────────
if [ "$JSON_OUTPUT" = false ]; then
    print_header
    print_info "Catalog Service: ${CATALOG_URL}"
fi

# Build query string
QUERY_STRING="pageNumber=${PAGE_NUMBER}&pageSize=${PAGE_SIZE}"

if [ -n "$SEARCH_TITLE" ]; then
    QUERY_STRING="${QUERY_STRING}&title=${SEARCH_TITLE}"
fi

if [ -n "$SEARCH_CODE" ]; then
    QUERY_STRING="${QUERY_STRING}&code=${SEARCH_CODE}"
fi

# Make API request
RESPONSE=$(curl -s -w "\n%{http_code}" "${CATALOG_URL}/v1/api/product?${QUERY_STRING}" \
    -H "Accept: application/json")

HTTP_CODE=$(echo "$RESPONSE" | tail -n1)
BODY=$(echo "$RESPONSE" | sed '$d')

if [ "$HTTP_CODE" != "200" ]; then
    print_error "Failed to fetch products. HTTP $HTTP_CODE"
    echo "$BODY"
    exit 1
fi

if [ "$JSON_OUTPUT" = true ]; then
    echo "$BODY"
    exit 0
fi

# Parse and display results
TOTAL_COUNT=$(echo "$BODY" | jq -r '.totalCount // 0')
PAGE_COUNT=$(echo "$BODY" | jq -r '.pageCount // 0')

echo ""
echo -e "${CYAN}${ICON_SEARCH} Found ${BOLD}${TOTAL_COUNT}${NC}${CYAN} products (Page ${PAGE_NUMBER}/${PAGE_COUNT})${NC}"
echo ""

# Print table header
printf "${BOLD}%-40s %-15s %-15s %-15s${NC}\n" "Title" "Code (SKU)" "Stock" "Active"
echo "────────────────────────────────────────────────────────────────────────────────────"

# Print products
echo "$BODY" | jq -r '.items[] | "\(.title)\t\(.code)\t\(.stock)\t\(.isActive)"' | while IFS=$'\t' read -r title code stock is_active; do
    # Truncate title if too long
    if [ ${#title} -gt 38 ]; then
        title="${title:0:35}..."
    fi
    
    # Format active status
    if [ "$is_active" = "true" ]; then
        active_status="${GREEN}✓ Active${NC}"
    else
        active_status="${RED}✗ Inactive${NC}"
    fi
    
    printf "%-40s %-15s %-15s %-15b\n" "$title" "$code" "$stock" "$active_status"
done

echo ""
echo "────────────────────────────────────────────────────────────────────────────────────"
echo ""
echo -e "${YELLOW}💡 نکته مهم برای ووکامرس:${NC}"
echo -e "   برای ثبت سفارش از ووکامرس، کد (Code/SKU) محصول در ووکامرس"
echo -e "   باید با کد محصول در سپیدار یکی باشد."
echo ""
echo -e "${CYAN}مثال:${NC}"
echo -e "   اگر محصولی در سپیدار با کد ${BOLD}1001${NC} دارید،"
echo -e "   در ووکامرس هم SKU آن محصول را ${BOLD}1001${NC} قرار دهید."
echo ""
