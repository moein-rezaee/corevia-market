[فارسی](changelog.fa.md)
# Change Log

## Unreleased
- Added per-route circuit breaker, exponential backoff, and jitter for broker publishing.
- Changed consumer failure handling to use delayed Redis Outbox retry instead of immediate RabbitMQ requeue.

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
