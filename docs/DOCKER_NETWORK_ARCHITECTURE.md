[فارسی](./DOCKER_NETWORK_ARCHITECTURE.fa.md)



```
┌─────────────────────────────────────────────────────────────────────────────┐
│                              EXTERNAL TRAFFIC                                │
│                                    ↓                                         │
├─────────────────────────────────────────────────────────────────────────────┤
│                           🌐 GATEWAY NETWORK                                 │
│                              172.29.0.0/16                                   │
│  ┌─────────────┐    ┌──────────────────┐                                    │
│  │   Gateway   │    │  SepidarGateway  │                                    │
│  │   :5280     │    │      :5090       │                                    │
│  └──────┬──────┘    └────────┬─────────┘                                    │
├─────────┼────────────────────┼──────────────────────────────────────────────┤
│         ↓                    ↓                                               │
│                        🔧 SERVICES NETWORK                                   │
│                           172.28.0.0/16                                      │
│  ┌────────────────────────────────────────────────────────────────────────┐ │
│  │  IdentityService  CustomerService  CatalogService   OrderService      │ │
│  │      :5270            :5265           :5267           :5271            │ │
│  │                                                                        │ │
│  │  InvoiceService   PaymentService   BasketService    OTPService        │ │
│  │      :5272            :5273           :5269           :5254            │ │
│  │                                                                        │ │
│  │              NotificationService    GitLab-Runner                      │ │
│  │                   :5260                                                │ │
│  └────────────────────────────────────────────────────────────────────────┘ │
├─────────────────────────────────────────────────────────────────────────────┤
│         ↓                                         ↓                          │
│  💾 DATA NETWORK                          📨 MESSAGING NETWORK              │
│    172.26.0.0/16                             172.27.0.0/16                   │
│  ┌──────────────────┐                    ┌──────────────────┐               │
│  │   PostgreSQL     │                    │    RabbitMQ      │               │
│  │   SQL Server     │                    │    (Future)      │               │
│  │   Redis          │                    │                  │               │
│  │   Portainer      │                    │  Notification    │               │
│  │   GitLab         │                    │  Service         │               │
│  └──────────────────┘                    └──────────────────┘               │
├─────────────────────────────────────────────────────────────────────────────┤
│                            🏗️ INFRA NETWORK                                 │
│                              172.25.0.0/16                                   │
│  ┌────────────────────────────────────────────────────────────────────────┐ │
│  │   GitLab   │   GitLab-Runner   │   Nexus   │   MinIO   │   Portainer  │ │
│  └────────────────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────────────────┘
```

---


### 1. Gateway Network (`gateway`)
| Property | Value |
|----------|-------|
| **Subnet** | `172.29.0.0/16` |
| **Gateway** | `172.29.0.1` |
| **Driver** | bridge |


---

### 2. Services Network (`services`)
| Property | Value |
|----------|-------|
| **Subnet** | `172.28.0.0/16` |
| **Gateway** | `172.28.0.1` |
| **Driver** | bridge |

| Service | IP (Dynamic) | Port |
|---------|--------------|------|
| identity-service | 172.28.x.x | 5270 |
| customer-service | 172.28.x.x | 5265 |
| catalog-service | 172.28.x.x | 5267 |
| order-service | 172.28.x.x | 5271 |
| invoice-service | 172.28.x.x | 5272 |
| payment-service | 172.28.x.x | 5273 |
| basket-service | 172.28.x.x | 5269 |
| otp-service | 172.28.x.x | 5254 |
| notification-service | 172.28.x.x | 5260 |
| gateway | 172.28.x.x | 5280 |
| sepidar-gateway | 172.28.x.x | 5090 |
| gitlab-runner | 172.28.x.x | - |
| consul | 172.28.x.x | 8500 |
| vault | 172.28.x.x | 8200 |


---

### 3. Data Network (`data`)
| Property | Value |
|----------|-------|
| **Subnet** | `172.26.0.0/16` |
| **Gateway** | `172.26.0.1` |
| **Driver** | bridge |

| Service | IP | Description |
|---------|-----|-------------|
| postgres | 172.26.0.2 | PostgreSQL Database |
| redis | 172.26.0.3 | Redis Cache |
| gitlab-runner | 172.26.0.5 | GitLab Runner |
| portainer | 172.26.0.6 | Portainer Management |

- `identity-service` → Postgres
- `basket-service` → Postgres
- `payment-service` → Postgres
- `customer-service` → SQL Server + Redis
- `catalog-service` → SQL Server + Redis
- `order-service` → SQL Server + Redis
- `invoice-service` → SQL Server + Redis
- `otp-service` → Redis
- `sepidar-gateway` → Redis

---

### 4. Messaging Network (`messaging`)
| Property | Value |
|----------|-------|
| **Subnet** | `172.27.0.0/16` |
| **Gateway** | `172.27.0.1` |
| **Driver** | bridge |

| Service | IP | Description |
|---------|-----|-------------|
| gitlab-runner | 172.27.0.2 | CI/CD Runner |

- `notification-service`
- `basket-service`

---

### 5. Infra Network (`infra`)
| Property | Value |
|----------|-------|
| **Subnet** | `172.25.0.0/16` |
| **Gateway** | `172.25.0.1` |
| **Driver** | bridge |

| Service | IP | Description |
|---------|-----|-------------|
| nexus | 172.25.0.2 | Nexus Repository (NuGet + Docker Registry) |
| gitlab | 172.25.0.3 | GitLab Server |
| gitlab-runner | 172.25.0.4 | GitLab CI/CD Runner |
| minio | 172.25.0.5 | MinIO Object Storage |
| portainer | 172.25.0.6 | Docker Management UI |
| consul | 172.25.0.7 | Consul Service Discovery |
| vault | 172.25.0.8 | Vault Secret Management |

---


| Service | gateway | services | data | messaging | infra |
|---------|:-------:|:--------:|:----:|:---------:|:-----:|
| **gateway** | ✅ | ✅ | ❌ | ❌ | ❌ |
| **sepidar-gateway** | ✅ | ✅ | ✅ | ❌ | ❌ |
| **identity-service** | ❌ | ✅ | ✅ | ❌ | ❌ |
| **customer-service** | ❌ | ✅ | ✅ | ❌ | ❌ |
| **catalog-service** | ❌ | ✅ | ✅ | ❌ | ❌ |
| **order-service** | ❌ | ✅ | ✅ | ✅ | ❌ |
| **invoice-service** | ❌ | ✅ | ✅ | ❌ | ❌ |
| **payment-service** | ❌ | ✅ | ✅ | ❌ | ❌ |
| **basket-service** | ❌ | ✅ | ✅ | ✅ | ❌ |
| **otp-service** | ❌ | ✅ | ✅ | ❌ | ❌ |
| **notification-service** | ❌ | ✅ | ❌ | ✅ | ❌ |
| **postgres** | ❌ | ❌ | ✅ | ❌ | ❌ |
| **sqlserver** | ❌ | ❌ | ✅ | ❌ | ❌ |
| **redis** | ❌ | ❌ | ✅ | ❌ | ❌ |
| **rabbitmq** | ❌ | ❌ | ❌ | ✅ | ❌ |
| **gitlab** | ❌ | ❌ | ✅ | ❌ | ✅ |
| **gitlab-runner** | ❌ | ✅ | ✅ | ✅ | ✅ |
| **nexus** | ❌ | ❌ | ❌ | ❌ | ✅ |
| **minio** | ❌ | ❌ | ❌ | ❌ | ✅ |
| **portainer** | ❌ | ❌ | ✅ | ❌ | ✅ |
| **consul** | ❌ | ✅ | ❌ | ❌ | ✅ |
| **vault** | ❌ | ✅ | ❌ | ❌ | ✅ |

---


```bash
docker network create --driver bridge --subnet 172.25.0.0/16 --gateway 172.25.0.1 infra
docker network create --driver bridge --subnet 172.26.0.0/16 --gateway 172.26.0.1 data
docker network create --driver bridge --subnet 172.27.0.0/16 --gateway 172.27.0.1 messaging
docker network create --driver bridge --subnet 172.28.0.0/16 --gateway 172.28.0.1 services
docker network create --driver bridge --subnet 172.29.0.0/16 --gateway 172.29.0.1 gateway
```


```bash
#!/bin/bash
# scripts/create-docker-networks.sh

networks=(
    "infra:172.25.0.0/16:172.25.0.1"
    "data:172.26.0.0/16:172.26.0.1"
    "messaging:172.27.0.0/16:172.27.0.1"
    "services:172.28.0.0/16:172.28.0.1"
    "gateway:172.29.0.0/16:172.29.0.1"
)

for network in "${networks[@]}"; do
    IFS=':' read -r name subnet gw <<< "$network"
    if ! docker network inspect "$name" >/dev/null 2>&1; then
        echo "Creating network: $name ($subnet)"
        docker network create --driver bridge --subnet "$subnet" --gateway "$gw" "$name"
    else
        echo "Network $name already exists"
    fi
done
```

---


```yaml
services:
  myservice:
    image: my-image:latest
    container_name: my-service
    networks:
      - services
      - data

networks:
  services:
    external: true
  data:
    external: true
```


```yaml
services:
  gateway:
    image: gateway:latest
    container_name: gateway
    ports:
      - "5280:5280"
    networks:
      - gateway
      - services

networks:
  gateway:
    external: true
  services:
    external: true
```

---


```bash
curl http://identity-service:5270/health
curl http://postgres:5432
curl http://redis:6379
```


---


### Best Practices

---

## Troubleshooting


```bash
docker network ls

docker network inspect services

docker network inspect services --format='{{range .Containers}}{{.Name}} {{end}}'
```


```bash
docker exec -it identity-service sh
ping postgres
curl http://otp-service:5254/health
```


|------|-----|--------|

---


| Service | Internal Port | External Port | Description |
|---------|---------------|---------------|-------------|
| gateway | 5280 | 5280 | API Gateway |
| sepidar-gateway | 5090 | 5090 | Sepidar Integration |
| identity-service | 5270 | 5270 | Authentication |
| customer-service | 5265 | 5265 | Customer Management |
| catalog-service | 5267 | 5267 | Product Catalog |
| order-service | 5271 | 5271 | Order Management |
| invoice-service | 5272 | 5272 | Invoice Management |
| payment-service | 5273 | 5273 | Payment Processing |
| basket-service | 5269 | 5269 | Shopping Basket |
| otp-service | 5254 | 5254 | OTP Generation |
| notification-service | 5260 | 5260 | Notifications |
| postgres | 5432 | - | PostgreSQL |
| sqlserver | 1433 | - | SQL Server |
| redis | 6379 | - | Redis Cache |
| rabbitmq | 5672 | - | Message Queue |
| nexus | 8081/8082 | 8081/8082 | NuGet + Docker |
| gitlab | 80/443 | 80/443 | Source Control |
| portainer | 9000 | 9000 | Docker UI |
| minio | 9000/9001 | 9000/9001 | Object Storage |

---


```
                    Internet
                        │
                        ▼
                   ┌─────────┐
                   │  Nginx  │ (Reverse Proxy)
                   └────┬────┘
                        │
           ┌────────────┼────────────┐
           ▼            ▼            ▼
      ┌─────────┐  ┌─────────┐  ┌─────────┐
      │ Gateway │  │ Sepidar │  │ GitLab  │
      │  :5280  │  │  :5090  │  │  :80    │
      └────┬────┘  └────┬────┘  └─────────┘
           │            │
           └─────┬──────┘
                 ▼
         ┌──────────────┐
         │   Services   │ (Microservices)
         │   Network    │
         └──────┬───────┘
                │
       ┌────────┼────────┐
       ▼        ▼        ▼
   ┌───────┐ ┌───────┐ ┌───────────┐
   │ Data  │ │ Msg   │ │   Infra   │
   │Network│ │Network│ │  Network  │
   └───────┘ └───────┘ └───────────┘
```

---


```bash
# Export network configuration
docker network inspect infra data messaging services gateway > networks-backup.json
```


```bash
docker network rm services
docker network create --driver bridge --subnet 172.28.0.0/16 services
```

---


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
