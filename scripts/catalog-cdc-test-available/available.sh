#!/bin/bash

#===============================================================================
#  Catalog CDC Available Test Script - NikPlus
#===============================================================================
# Flow (single product per run):
#   1) Upload one image to MinIO under product/<code>/image_1.<ext>
#   2) Insert one product
#   3) Insert one ItemStockSummary row with quantity = 0 for a warehouse
#   4) Increase warehouse quantity by +3 (publish ProductBecameAvailable event via CDC)
#===============================================================================

set -e
set -o pipefail

DEFAULT_SERVER="localhost"
DEFAULT_PORT="1433"
DEFAULT_USER="sa"
DEFAULT_DB="sepidarDB"
DEFAULT_CREATOR="12"
DEFAULT_UNIT_REF="1"
DEFAULT_TITLE_PREFIX="CDC Available Test Product"
DEFAULT_CODE_PREFIX="CDC-AVAILABLE"
DEFAULT_IMAGE_FILE="test.jpeg"
DEFAULT_MINIO_ENDPOINT="http://198.51.100.155:9001"
DEFAULT_MINIO_BUCKET="nik-plus"
DEFAULT_MINIO_PRODUCT_ROOT="product"
DEFAULT_AVAILABLE_QTY="3"
DEFAULT_STOCK_REF="1"
DEFAULT_FISCAL_YEAR_REF="5"

SQL_SERVER="${DEFAULT_SERVER}"
SQL_PORT="${DEFAULT_PORT}"
SQL_USER="${DEFAULT_USER}"
SQL_PASSWORD="${SQLSERVER_PASSWORD:-}"
SQL_DB="${DEFAULT_DB}"
CREATOR_ID="${DEFAULT_CREATOR}"
UNIT_REF="${DEFAULT_UNIT_REF}"
TITLE_PREFIX="${DEFAULT_TITLE_PREFIX}"
CODE_PREFIX="${DEFAULT_CODE_PREFIX}"
DRY_RUN=false
IMAGE_FILE="${DEFAULT_IMAGE_FILE}"
MINIO_ENDPOINT="${MINIO_ENDPOINT:-${DEFAULT_MINIO_ENDPOINT}}"
MINIO_BUCKET="${MINIO_BUCKET:-${DEFAULT_MINIO_BUCKET}}"
MINIO_ACCESS_KEY="${MINIO_ACCESS_KEY:-${MINIO_ROOT_USER:-}}"
MINIO_SECRET_KEY="${MINIO_SECRET_KEY:-${MINIO_ROOT_PASSWORD:-}}"
MINIO_PRODUCT_ROOT="${MINIO_PRODUCT_ROOT:-${DEFAULT_MINIO_PRODUCT_ROOT}}"
AVAILABLE_QTY="${DEFAULT_AVAILABLE_QTY}"
STOCK_REF="${DEFAULT_STOCK_REF}"
FISCAL_YEAR_REF="${DEFAULT_FISCAL_YEAR_REF}"

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"

print_help() {
  cat <<USAGE
Usage: $0 [options]

Options:
  -S, --server          SQL Server host (default: ${DEFAULT_SERVER})
  -P, --port            SQL Server port (default: ${DEFAULT_PORT})
  -U, --user            SQL username (default: ${DEFAULT_USER})
  -p, --password        SQL password (or SQLSERVER_PASSWORD env)
  -d, --database        Database name (default: ${DEFAULT_DB})
  -C, --creator         Creator/LastModifier value (default: ${DEFAULT_CREATOR})
  -u, --unit-ref        UnitRef/SaleUnitRef (default: ${DEFAULT_UNIT_REF})
  -t, --title-prefix    Product title prefix (default: ${DEFAULT_TITLE_PREFIX})
  -c, --code-prefix     Product code prefix (default: ${DEFAULT_CODE_PREFIX})
  -i, --image           Image filename in this folder (default: ${DEFAULT_IMAGE_FILE})
  -m, --minio-endpoint  MinIO endpoint (default: ${DEFAULT_MINIO_ENDPOINT})
  -b, --bucket          MinIO bucket (default: ${DEFAULT_MINIO_BUCKET})
  -a, --access-key      MinIO access key (or MINIO_ROOT_USER env)
  -k, --secret-key      MinIO secret key (or MINIO_ROOT_PASSWORD env)
  -q, --quantity        Stock increment quantity (default: ${DEFAULT_AVAILABLE_QTY})
  -s, --stock-ref       Warehouse StockRef (default: ${DEFAULT_STOCK_REF})
  -f, --fiscal-year     FiscalYearRef for ItemStockSummary row (default: ${DEFAULT_FISCAL_YEAR_REF})
  -n, --dry-run         Print execution plan only
  -h, --help            Show help
USAGE
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    -S|--server) SQL_SERVER="$2"; shift 2 ;;
    -P|--port) SQL_PORT="$2"; shift 2 ;;
    -U|--user) SQL_USER="$2"; shift 2 ;;
    -p|--password) SQL_PASSWORD="$2"; shift 2 ;;
    -d|--database) SQL_DB="$2"; shift 2 ;;
    -C|--creator) CREATOR_ID="$2"; shift 2 ;;
    -u|--unit-ref) UNIT_REF="$2"; shift 2 ;;
    -t|--title-prefix) TITLE_PREFIX="$2"; shift 2 ;;
    -c|--code-prefix) CODE_PREFIX="$2"; shift 2 ;;
    -i|--image) IMAGE_FILE="$2"; shift 2 ;;
    -m|--minio-endpoint) MINIO_ENDPOINT="$2"; shift 2 ;;
    -b|--bucket) MINIO_BUCKET="$2"; shift 2 ;;
    -a|--access-key) MINIO_ACCESS_KEY="$2"; shift 2 ;;
    -k|--secret-key) MINIO_SECRET_KEY="$2"; shift 2 ;;
    -q|--quantity) AVAILABLE_QTY="$2"; shift 2 ;;
    -s|--stock-ref) STOCK_REF="$2"; shift 2 ;;
    -f|--fiscal-year) FISCAL_YEAR_REF="$2"; shift 2 ;;
    -n|--dry-run) DRY_RUN=true; shift ;;
    -h|--help) print_help; exit 0 ;;
    *) echo "Unknown option: $1" >&2; print_help; exit 1 ;;
  esac
done

if [[ -z "${SQL_PASSWORD}" && "${DRY_RUN}" = false ]]; then
  echo "Error: SQL password is required." >&2
  exit 1
fi

if ! [[ "${AVAILABLE_QTY}" =~ ^[0-9]+$ ]] || [[ "${AVAILABLE_QTY}" -le 0 ]]; then
  echo "Error: --quantity must be a positive integer." >&2
  exit 1
fi

if ! [[ "${STOCK_REF}" =~ ^[0-9]+$ ]] || [[ "${STOCK_REF}" -le 0 ]]; then
  echo "Error: --stock-ref must be a positive integer." >&2
  exit 1
fi

if ! [[ "${FISCAL_YEAR_REF}" =~ ^[0-9]+$ ]] || [[ "${FISCAL_YEAR_REF}" -le 0 ]]; then
  echo "Error: --fiscal-year must be a positive integer." >&2
  exit 1
fi

IMAGE_PATH="${SCRIPT_DIR}/${IMAGE_FILE}"
HAS_MINIO_CREDENTIALS=false
if [[ -n "${MINIO_ACCESS_KEY}" && -n "${MINIO_SECRET_KEY}" ]]; then
  HAS_MINIO_CREDENTIALS=true
fi
if [[ "${HAS_MINIO_CREDENTIALS}" = true && ! -f "${IMAGE_PATH}" ]]; then
  echo "Error: image file not found: ${IMAGE_PATH}" >&2
  exit 1
fi

sql_scalar() {
  local query="$1"
  sqlcmd -h -1 -W -S "${SQL_SERVER},${SQL_PORT}" -U "${SQL_USER}" -P "${SQL_PASSWORD}" -d "${SQL_DB}" -Q "${query}" | tr -d '\r' | sed '/^\s*$/d' | tail -n 1
}

upload_to_minio_s3v4() {
  local file_path="$1"
  local object_key="$2"
  local content_type="$3"

  local bucket_url="${MINIO_ENDPOINT%/}/${MINIO_BUCKET}"
  local upload_url="${bucket_url}/${object_key}"

  local bucket_code
  bucket_code="$(curl -sS -o /tmp/minio_bucket_result.out -w "%{http_code}" \
      --aws-sigv4 "aws:amz:us-east-1:s3" \
      --user "${MINIO_ACCESS_KEY}:${MINIO_SECRET_KEY}" \
      -X PUT "${bucket_url}")"

  if [[ "${bucket_code}" != "200" && "${bucket_code}" != "409" ]]; then
    echo "Error: MinIO ensure bucket failed with HTTP ${bucket_code}." >&2
    cat /tmp/minio_bucket_result.out >&2 || true
    return 1
  fi

  local http_code
  http_code="$(curl -sS -o /tmp/minio_upload_result.out -w "%{http_code}" \
      --aws-sigv4 "aws:amz:us-east-1:s3" \
      --user "${MINIO_ACCESS_KEY}:${MINIO_SECRET_KEY}" \
      -X PUT "${upload_url}" \
      -H "Content-Type: ${content_type}" \
      --data-binary @"${file_path}")"

  if [[ "${http_code}" != "200" ]]; then
    echo "Error: MinIO upload failed with HTTP ${http_code}." >&2
    cat /tmp/minio_upload_result.out >&2 || true
    return 1
  fi
}

NEW_ID_QUERY="SET NOCOUNT ON; DECLARE @id INT; EXEC FMK.spGetNextId @TableName=N'INV.Item', @Id=@id OUTPUT; SELECT @id;"
if [[ "${DRY_RUN}" = false ]]; then
  NEXT_ITEM_ID="$(sql_scalar "${NEW_ID_QUERY}")"
  NEXT_ITEM_STOCK_SUMMARY_ID="$(sql_scalar "SET NOCOUNT ON; DECLARE @id INT; EXEC FMK.spGetNextId @TableName=N'INV.ItemStockSummary', @Id=@id OUTPUT; SELECT @id;")"
else
  NEXT_ITEM_ID="<NEXT_ITEM_ID>"
  NEXT_ITEM_STOCK_SUMMARY_ID="<NEXT_ITEM_STOCK_SUMMARY_ID>"
fi

STAMP="$(date +%Y%m%d%H%M%S)"
PRODUCT_CODE="${CODE_PREFIX}-${STAMP}-${NEXT_ITEM_ID}"
PRODUCT_TITLE="${TITLE_PREFIX} ${PRODUCT_CODE}"

image_ext="${IMAGE_FILE##*.}"
image_ext="$(echo "${image_ext}" | tr '[:upper:]' '[:lower:]')"
OBJECT_KEY="${MINIO_PRODUCT_ROOT%/}/${PRODUCT_CODE}/image_1.${image_ext}"

SQL_QUERY="
SET NOCOUNT ON;
DECLARE @newId INT = ${NEXT_ITEM_ID};
DECLARE @newSummaryId INT = ${NEXT_ITEM_STOCK_SUMMARY_ID};
DECLARE @code NVARCHAR(64) = N'${PRODUCT_CODE}';
DECLARE @title NVARCHAR(200) = N'${PRODUCT_TITLE}';

IF EXISTS (SELECT 1 FROM INV.Item WHERE ItemID = @newId OR Code = @code)
BEGIN
    THROW 50000, 'Generated ItemID or Code already exists. Retry script.', 1;
END;

INSERT INTO INV.Item
(
    ItemID, Type, Code, Title, Title_En, BarCode, UnitRef, SecondaryUnitRef,
    IsUnitRatioConstant, UnitsRatio, MinimumAmount, MaximumAmount, CanHaveTracing,
    TracingCategoryRef, IsPricingBasedOnTracing, TaxExempt, TaxExemptPurchase, Sellable,
    DefaultStockRef, PurchaseGroupRef, SaleGroupRef, CompoundBarcodeRef, ItemCategoryRef,
    Creator, CreationDate, LastModifier, LastModificationDate, Version, IsActive,
    AccountSLRef, TaxRate, DutyRate, CodingGroupRef, SerialTracking, Weight, Volume, IranCode
)
VALUES
(
    @newId, 1, @code, @title, @title, NULL, ${UNIT_REF}, NULL,
    1, NULL, NULL, NULL, 0,
    NULL, 0, 0, 0, 1,
    NULL, NULL, NULL, NULL, NULL,
    ${CREATOR_ID}, GETDATE(), ${CREATOR_ID}, GETDATE(), 0, 1,
    NULL, 0, 0, NULL, 0, NULL, NULL, NULL
);

IF EXISTS (SELECT 1 FROM INV.ItemStockSummary WHERE ItemStockSummaryID = @newSummaryId)
BEGIN
    THROW 50000, 'Generated ItemStockSummaryID already exists. Retry script.', 1;
END;

INSERT INTO INV.ItemStockSummary
(
    ItemStockSummaryID, StockRef, ItemRef, TracingRef, [Order], UnitRef,
    InputQuantity, OutputQuantity, SaleQuantity, SaleWithReserveQuantity,
    FiscalYearRef, FeedFromClosingOperation
)
VALUES
(
    @newSummaryId, ${STOCK_REF}, @newId, NULL, 1, ${UNIT_REF},
    0, 0, 0, 0,
    ${FISCAL_YEAR_REF}, 0
);

UPDATE INV.ItemStockSummary
SET InputQuantity = InputQuantity + ${AVAILABLE_QTY}
WHERE ItemStockSummaryID = @newSummaryId;

SELECT @newId AS InsertedItemId, @code AS InsertedCode, @title AS InsertedTitle, @newSummaryId AS ItemStockSummaryId;
"

if [[ "${DRY_RUN}" = true ]]; then
  echo "Dry-run mode enabled."
  echo "Step 1: upload one image to MinIO"
  echo "  file: ${IMAGE_PATH}"
  echo "  object: ${OBJECT_KEY}"
  echo "  endpoint: ${MINIO_ENDPOINT}"
  echo "  bucket: ${MINIO_BUCKET}"
  echo "Step 2: insert one product"
  echo "Step 3: insert one ItemStockSummary row with quantity=0"
  echo "Step 4: increase warehouse quantity by +${AVAILABLE_QTY}"
  echo "Warehouse StockRef: ${STOCK_REF}"
  echo "${SQL_QUERY}"
  exit 0
fi

if [[ "${HAS_MINIO_CREDENTIALS}" = true ]]; then
  echo "Uploading image to MinIO: ${OBJECT_KEY}"
  upload_to_minio_s3v4 "${IMAGE_PATH}" "${OBJECT_KEY}" "image/${image_ext}"
else
  echo "Image upload skipped (MinIO credentials were not provided)."
fi

echo "Inserting product and toggling warehouse stock (0 -> +${AVAILABLE_QTY}) in INV.ItemStockSummary"
sqlcmd \
  -b \
  -S "${SQL_SERVER},${SQL_PORT}" \
  -U "${SQL_USER}" \
  -P "${SQL_PASSWORD}" \
  -d "${SQL_DB}" \
  -Q "${SQL_QUERY}"

echo "Done. One image uploaded and one available-flow product processed."
echo "ProductCode: ${PRODUCT_CODE}"
echo "MinIOObject: ${OBJECT_KEY}"
echo "StockRef: ${STOCK_REF}"
