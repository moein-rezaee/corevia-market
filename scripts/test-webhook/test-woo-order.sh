#!/bin/bash

#===============================================================================
#  WooCommerce Webhook Test Script
#===============================================================================
#
#  تست وب‌هوک ثبت سفارش از ووکامرس به سپیدار
#  با استفاده از محصولات seed شده در جدول WooSepidarItemMapping
#
#===============================================================================

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
PURPLE='\033[0;35m'
CYAN='\033[0;36m'
WHITE='\033[1;37m'
NC='\033[0m'
BOLD='\033[1m'

# Default settings
ORDER_SERVICE_URL="${ORDER_SERVICE_URL:-http://localhost:5268}"
WEBHOOK_ENDPOINT="/v1/api/webhooks/woocommerce/order"

print_header() {
    echo ""
    echo -e "${PURPLE}╔══════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${PURPLE}║${NC}       🛒 ${BOLD}${WHITE}WooCommerce Webhook Test${NC}       ${PURPLE}║${NC}"
    echo -e "${PURPLE}╚══════════════════════════════════════════════════════════════╝${NC}"
    echo ""
}

print_info() {
    echo -e "${BLUE}ℹ️  $1${NC}"
}

print_success() {
    echo -e "${GREEN}✅ $1${NC}"
}

print_error() {
    echo -e "${RED}❌ $1${NC}"
}

print_header

# Test data - using seed data from WooSepidarItemMapping
# Product: آرمیچر استارت پراید اتحاد موتور
# SepidarItemId: fd72be24-be24-8ce2-d4d6-2a6043b944ee
# SepidarItemCode/SKU: 90005580

ORDER_NUMBER="WOO-TEST-$(date +%s)"
CUSTOMER_PHONE="09123456789"
CUSTOMER_EMAIL="test@example.com"

print_info "Order Service URL: ${ORDER_SERVICE_URL}"
print_info "Order Number: ${ORDER_NUMBER}"
print_info "Customer Phone: ${CUSTOMER_PHONE}"
echo ""

# WooCommerce webhook payload
PAYLOAD=$(cat <<EOF
{
    "id": 12345,
    "number": "${ORDER_NUMBER}",
    "status": "processing",
    "currency": "IRR",
    "total": "9400000",
    "total_tax": "0",
    "payment_method": "cod",
    "payment_method_title": "پرداخت در محل",
    "billing": {
        "first_name": "تست",
        "last_name": "ووکامرس",
        "email": "${CUSTOMER_EMAIL}",
        "phone": "${CUSTOMER_PHONE}",
        "address_1": "تهران، خیابان آزادی",
        "city": "تهران",
        "state": "تهران",
        "postcode": "1234567890"
    },
    "shipping": {
        "first_name": "تست",
        "last_name": "ووکامرس",
        "address_1": "تهران، خیابان آزادی",
        "city": "تهران",
        "state": "تهران",
        "postcode": "1234567890"
    },
    "line_items": [
        {
            "id": 1,
            "product_id": 100,
            "sku": "90005580",
            "name": "آرمیچر استارت پراید اتحاد موتور",
            "quantity": 1,
            "price": "9400000",
            "subtotal": "9400000",
            "total": "9400000",
            "total_tax": "0"
        }
    ],
    "customer_id": 1,
    "customer_note": "تست webhook از اسکریپت"
}
EOF
)

print_info "Sending webhook request..."
echo ""
echo -e "${CYAN}Payload:${NC}"
echo "$PAYLOAD" | jq '.' 2>/dev/null || echo "$PAYLOAD"
echo ""

# Send request
RESPONSE=$(curl -s -w "\n%{http_code}" \
    -X POST "${ORDER_SERVICE_URL}${WEBHOOK_ENDPOINT}" \
    -H "Content-Type: application/json" \
    -H "X-WC-Webhook-Topic: order.created" \
    -H "X-WC-Webhook-Source: https://test-store.com" \
    -d "$PAYLOAD")

HTTP_CODE=$(echo "$RESPONSE" | tail -n1)
BODY=$(echo "$RESPONSE" | sed '$d')

echo -e "${CYAN}Response (HTTP ${HTTP_CODE}):${NC}"
echo "$BODY" | jq '.' 2>/dev/null || echo "$BODY"
echo ""

if [ "$HTTP_CODE" = "200" ] || [ "$HTTP_CODE" = "201" ]; then
    print_success "Webhook processed successfully!"
    
    # Extract details from response
    SUCCESS=$(echo "$BODY" | jq -r '.success // empty' 2>/dev/null)
    ORDER_ID=$(echo "$BODY" | jq -r '.orderBusinessId // empty' 2>/dev/null)
    CUSTOMER_ID=$(echo "$BODY" | jq -r '.customerBusinessId // empty' 2>/dev/null)
    
    if [ "$SUCCESS" = "true" ]; then
        echo ""
        echo -e "${GREEN}╔══════════════════════════════════════════════════════════════╗${NC}"
        echo -e "${GREEN}║${NC}              ✅ ${BOLD}Order Created Successfully!${NC}              ${GREEN}║${NC}"
        echo -e "${GREEN}╠══════════════════════════════════════════════════════════════╣${NC}"
        echo -e "${GREEN}║${NC} Order ID:    ${WHITE}${ORDER_ID}${NC}"
        echo -e "${GREEN}║${NC} Customer ID: ${WHITE}${CUSTOMER_ID}${NC}"
        echo -e "${GREEN}╚══════════════════════════════════════════════════════════════╝${NC}"
    else
        ERROR=$(echo "$BODY" | jq -r '.errorMessage // empty' 2>/dev/null)
        print_error "Order creation failed: $ERROR"
    fi
else
    print_error "Webhook failed with HTTP $HTTP_CODE"
fi

echo ""
