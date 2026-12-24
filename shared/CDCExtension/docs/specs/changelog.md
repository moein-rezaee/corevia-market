[فارسی](changelog.fa.md)
# Change Log

## Version 1.0.4

### Fixed
- SQL Server Change Tracking enablement detection now queries `sys.change_tracking_databases` for the current database, preventing Catalog startup failure on SQL Server Express.

## Version 1.0.2

### Changed
- SQL Server CDC capture bootstrap now attempts `sys.sp_cdc_start_job` before SQL Server Agent service-control startup, avoiding misleading Agent warnings when direct CDC job startup succeeds or the job is already running.

## Version 1.0.1

### Changed
- `AutoEnableCDC` now repairs invalid SQL Server `dbo` database ownership before enabling database CDC, when the service login has permission.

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
