[فارسی](./GETTING_STARTED.fa.md)

# Getting Started - Local Development Setup

Last Updated: 2026-04-12
Owner: Platform Engineering
Status: Active
Version: 1.0.0

## Purpose
This guide helps developers set up the complete OnlineShop project locally for development.

## Scope
- Repository cloning and initialization
- Backend (.NET) setup
- Frontend (Vue 3 / Nuxt 3) setup
- Infrastructure (Docker Compose) setup
- Database initialization and seeding
- Running services locally
- Verification and health checks

## Prerequisites
- Basic command-line knowledge
- Git installed (`git --version`)
- 8GB RAM minimum (16GB recommended)
- 20GB free disk space
- Internet access for package downloads

### System Requirements

**macOS:**
- Homebrew installed
- macOS 12+

**Linux (Ubuntu 20.04+):**
- Apt or similar package manager
- Docker and Docker Compose compatible

**Windows 10/11:**
- WSL2 configured (recommended)
- Docker Desktop installed

## Configuration

### Environment Setup
1. Install required tools (see below per OS)
2. Clone the repository
3. Copy `.env.example` files to `.env`
4. Configure local values in `.env` files

### Required Tools
- **Git** (2.40+)
- **Docker** (20.10+) and **Docker Compose** (2.0+)
- **.NET SDK** (9.0+)
- **Node.js** (18.10+) with **npm** (9.0+)

## Run / Usage

### Step 1: Clone Repository
```bash
git clone https://github.com/yourusername/OnlineShop.git
cd OnlineShop
```

### Step 2: Install System Dependencies

**macOS:**
```bash
brew install docker node@18 dotnet-sdk@9
```

**Ubuntu/Debian:**
```bash
sudo apt update
sudo apt install docker.io docker-compose nodejs npm
sudo usermod -aG docker $USER
newgrp docker
```

**Windows (with WSL2):**
```powershell
# Install Docker Desktop
# Install .NET from https://dotnet.microsoft.com/download
# Install Node.js from https://nodejs.org/
```

### Step 3: Start Infrastructure (Docker Compose)
```bash
cd corevia-legacy
docker compose up -d
# Wait for all services to be healthy (~2 minutes)
docker compose ps
```

### Step 4: Setup Backend Services
```bash
# Restore and build all services
dotnet build Corevia.sln

# Run database migrations (if applicable)
# (Per-service instructions in respective README.md)
```

### Step 5: Setup Frontend
```bash
cd ../corevia-nikplus-ui
npm install
npm run dev
# Frontend should be available at http://localhost:3000
```

### Step 6: Verify Everything
```bash
# Check all services are running
docker compose -f infrastructure/docker-compose.yml ps

# Test Gateway
curl -s http://localhost:5280/health | jq .

# Check frontend
curl -s http://localhost:3000
```

## Validation / Verification

✅ **All services healthy:**
```bash
docker compose -f infrastructure/docker-compose.yml ps
```

✅ **Gateway responding:**
```bash
curl -s http://localhost:5280/health
```

✅ **Frontend running:**
```bash
curl -s http://localhost:3000 | grep -o "<title>.*</title>"
```

✅ **Backend service:**
```bash
# Example: IdentityService
curl -s http://localhost:5270/health
```

## Troubleshooting

### Docker issues
- **Container fails to start:** `docker logs <container_name>`
- **Port already in use:** `sudo lsof -i :<port>` and kill the process
- **Out of disk space:** `docker system prune -a --volumes`

### Backend (.NET) issues
- **Build fails:** Ensure .NET 9 SDK: `dotnet --version`
- **Database connection:** Check connection string in `.env`
- **Migration issues:** See service-specific README.md

### Frontend (Node.js) issues
- **npm install fails:** Try `npm cache clean --force`
- **Port 3000 in use:** Change in `nuxt.config.ts`
- **Hot reload not working:** Check file watcher limits: `ulimit -n`

### General debugging
- Check all `.env` files are copied from `.env.example`
- Ensure Docker daemon is running: `docker ps`
- Check network: `docker network ls` (should have `onlineshop_default`)
- Review service logs: `docker compose logs <service_name>`

## Change Log
- 2026-04-12: Getting Started guide created
- Include per-service setup instructions (should reference service README.md)

## Ownership
- Platform Engineering
- DevOps Team

## Next Steps
- Read [../architecture/README.md](../architecture/README.md) for system overview
- Read service README.md for service-specific setup
- Read [../guidelines/README.md](../guidelines/README.md) for coding standards
