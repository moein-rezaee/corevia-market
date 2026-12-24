[فارسی](./README.fa.md)

# Testing Documentation

Last Updated: 2026-04-12
Owner: QA & Platform Engineering
Status: Active
Version: 1.0.0

## Purpose
This directory contains testing strategies, guides, and standards for the OnlineShop project.

## Scope
- Unit testing frameworks and patterns
- Integration testing setup
- End-to-end testing (E2E)
- Performance and load testing
- Test data and seeding strategies
- CI/CD testing pipeline

## Prerequisites
- Familiarity with testing concepts (unit, integration, E2E)
- Understanding of the project architecture
- Access to test environments
- Knowledge of the test frameworks (xUnit for C#, Jest/Vitest for TypeScript)

## Contents

### Testing Guides by Layer
- [UNIT_TESTING.md](./UNIT_TESTING.md) - Unit testing patterns and examples
- [INTEGRATION_TESTING.md](./INTEGRATION_TESTING.md) - Integration test setup and best practices
- [E2E_TESTING.md](./E2E_TESTING.md) - End-to-end testing with Cypress/Playwright
- [PERFORMANCE_TESTING.md](./PERFORMANCE_TESTING.md) - Load testing and performance benchmarks

### Backend Testing
- [BACKEND_TEST_SETUP.md](./BACKEND_TEST_SETUP.md) - C# testing frameworks and conventions
- [MOCKING_STRATEGIES.md](./MOCKING_STRATEGIES.md) - Unit and integration test mocking
- [DATABASE_TESTING.md](./DATABASE_TESTING.md) - Database seeding and test fixtures
- [INTEGRATION_EVENTS_TESTING.md](./INTEGRATION_EVENTS_TESTING.md) - Testing async event flows

### Frontend Testing
- [FRONTEND_TEST_SETUP.md](./FRONTEND_TEST_SETUP.md) - Vue 3 / Nuxt 3 testing
- [COMPONENT_TESTING.md](./COMPONENT_TESTING.md) - Vue component unit and snapshot tests
- [VITEST_SETUP.md](./VITEST_SETUP.md) - Vitest configuration and usage
- [E2E_FRONTEND.md](./E2E_FRONTEND.md) - Frontend E2E with Cypress/Playwright

### Test Data & Seeding
- [TEST_DATA_STRATEGY.md](./TEST_DATA_STRATEGY.md) - Test data management
- [DATABASE_SEEDING.md](./DATABASE_SEEDING.md) - Seeding scripts and fixtures
- [MOCK_SERVICES.md](./MOCK_SERVICES.md) - Running mock/stub services for tests

### CI/CD Testing
- [CI_TESTING_PIPELINE.md](./CI_TESTING_PIPELINE.md) - GitLab CI test stages
- [COVERAGE_REPORTING.md](./COVERAGE_REPORTING.md) - Code coverage thresholds and reports
- [TEST_ARTIFACT_MANAGEMENT.md](./TEST_ARTIFACT_MANAGEMENT.md) - Storing and retrieving test results

## Configuration
- Backend test projects: `<Service>.Tests.csproj`, `<Service>.IntegrationTests.csproj`
- Frontend test config: `vitest.config.ts`, `cypress.config.ts` in `../corevia-nikplus-ui/`
- Test data: `test-data/` or `fixtures/` in each service
- CI config: `.gitlab-ci.yml` with test stages

## Run / Usage

### Running tests locally:
1. **Backend (C#):**
   ```bash
   dotnet test <Service>.Tests.csproj
   dotnet test <Service>.IntegrationTests.csproj
   ```

2. **Frontend (TypeScript/Vue):**
   ```bash
   cd ../corevia-nikplus-ui
   npm run test
   npm run test:e2e
   ```

### Before committing:
- Ensure all local tests pass
- Check code coverage meets minimum threshold
- See [TESTING_STANDARDS.md](../guidelines/TESTING_STANDARDS.md)

### In CI/CD:
- All tests run automatically on PR
- Coverage reports generated and commented
- Failing tests block merge

## Validation / Verification
- All service changes must have unit tests
- Integration points must have integration tests
- Customer-facing changes should have E2E tests
- Coverage threshold: 70% minimum (per service)
- Run tests: `scripts/test/run-all.sh` (if available)

## Troubleshooting
- **Test fails locally but passes in CI?** Check environment variables and test data
- **Timeout in integration tests?** Review database setup and seeding time
- **Flaky E2E tests?** Check async/await patterns and wait conditions
- **Low coverage?** Review untested code paths and add tests
- **Performance test failures?** See [PERFORMANCE_TESTING.md](./PERFORMANCE_TESTING.md)

## Change Log
- 2026-04-12: Testing documentation directory created with placeholder structure

## Ownership
- QA Team
- Platform Engineering
- Individual service teams (for their test coverage)
