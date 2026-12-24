[فارسی](changelog.fa.md)
# Change Log

## 1.1.2 (2026-09-09)
- Fixed bounded file logger compilation by explicitly importing text/IO APIs and qualifying `System.IO.File` inside the `Logging.Core.File` namespace.
- Kept the 50 MiB bound and retention behavior unchanged.

## 2026-09-09
- Normalize oversized existing service logs during provider startup.

## Version 1.0.1

### Added
- Added optional `COREVIA_LOG_DIR` file logging for native service installs. Services now write their own `service.log` file when the environment key is provided.

## Version 1.1.0 (2026-08-05)

### Changed
- Added Production-only Warning filters for noisy framework, Entity Framework, HTTP client, and Ocelot categories while preserving application Information logging.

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
