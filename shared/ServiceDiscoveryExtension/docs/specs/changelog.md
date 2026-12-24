[فارسی](changelog.fa.md)
# Change Log

## Version 1.0.3 (2026-04-30)

### Added
- Added node-level endpoint filtering support with `Consul.BlockedNodeNames`.
- Added strict mode `Consul.RequireNonBlockedNode` to fail fast when all discovered endpoints are on blocked nodes.
- Added endpoint `NodeName` mapping (`Node.Node`) for policy-driven filtering.

## Version 1.0.2 (2026-04-22)

### Fixed
- Service discovery now falls back to shared runtime bootstrap keys `CONSUL_HTTP_ADDR` and `CONSUL_HTTP_TOKEN` when `ServiceDiscovery:Consul:*` is not explicitly provisioned.

## Version 1.0.1 (2026-04-15)

### Added
- Explicit consumer contract to use shared `ResolveBaseUrlOrThrow` for dependency base-url resolution.

### Changed
- Clarified that local ad hoc resolver helpers in services are non-compliant.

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
