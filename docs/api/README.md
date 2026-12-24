[فارسی](./README.fa.md)

# API Documentation

Last Updated: 2026-04-12
Owner: Platform Engineering
Status: Active
Version: 1.0.0

## Purpose
This directory contains API specifications and endpoint documentation for all OnlineShop services.

## Scope
- Service-by-service API endpoints
- Request/response contracts
- Error handling and status codes
- Authentication and authorization
- Rate limiting and quotas
- Integration examples

## Prerequisites
- Understanding of REST and gRPC concepts
- Knowledge of service names and their responsibilities
- Bearer token or API key for testing (where applicable)

## Contents

### Service APIs
Each service has its own API documentation:

- [identity-api.md](./identity-api.md) - IdentityService endpoints
- [catalog-api.md](./catalog-api.md) - CatalogService endpoints
- [basket-api.md](./basket-api.md) - BasketService endpoints
- [order-api.md](./order-api.md) - OrderService endpoints
- [payment-api.md](./payment-api.md) - PaymentService endpoints
- [invoice-api.md](./invoice-api.md) - InvoiceService endpoints
- [customer-api.md](./customer-api.md) - CustomerService endpoints
- [notification-api.md](./notification-api.md) - NotificationService endpoints
- [otp-api.md](./otp-api.md) - OTPService endpoints

### Cross-Service APIs
- [gateway-api.md](./gateway-api.md) - Gateway routing and aggregation
- [integration-events.md](./integration-events.md) - Event contracts between services
- [integration-protocols.md](./integration-protocols.md) - gRPC, HTTP, message queue contracts

### API Standards
- [ERROR_HANDLING.md](./ERROR_HANDLING.md) - Standard error responses and codes
- [PAGINATION.md](./PAGINATION.md) - Pagination standards
- [VERSIONING.md](./VERSIONING.md) - API versioning strategy
- [AUTHENTICATION.md](./AUTHENTICATION.md) - Authentication and authorization patterns

## Configuration
- Swagger/OpenAPI specs: `<Service>/docs/openapi.yaml` or via `/swagger` endpoint
- gRPC proto files: `<Service>/protos/*.proto`
- Postman collections: `docs/postman/` (one per service)
- Integration event schemas: `docs/api/events/` or in `<Service>/docs/specs/`

## Run / Usage

### For developers integrating a service:
1. Find the service in this directory
2. Read the endpoint documentation
3. Check error handling and status codes
4. Review authentication requirements
5. Test with provided Postman collections or `curl` examples

### For API consumers (external partners):
1. Start with [AUTHENTICATION.md](./AUTHENTICATION.md)
2. Find your service in the contents above
3. Review endpoint request/response format
4. Test integration against staging environment
5. Refer to [../integrations/](../integrations/) for end-to-end flows

## Validation / Verification
- All service endpoints must have documented contracts
- All error codes must be listed in ERROR_HANDLING.md
- Swagger/OpenAPI specs must be kept in sync with actual endpoints
- Integration events must match contracts in specs
- Run validation: `scripts/docs/audit.sh`

## Troubleshooting
- **Endpoint not found?** Check service README and swagger endpoint
- **Authentication failing?** Read [AUTHENTICATION.md](./AUTHENTICATION.md)
- **Error response unexpected?** Check [ERROR_HANDLING.md](./ERROR_HANDLING.md)
- **Event structure mismatch?** Check [integration-events.md](./integration-events.md)
- **Rate limited?** Check service README for rate limit headers

## Change Log
- 2026-04-12: API documentation directory created with placeholder structure

## Ownership
- Platform Engineering
- Service teams (for their own API docs)
