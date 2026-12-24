[فارسی](changelog.fa.md)
# Change Log

## Version 1.0.3 - 2026-07-03

### Fixed
- Fixed EventAuth introspection endpoint resolution so `/introspect` is treated as an Identity-relative path instead of a `file://` URL on macOS.
- Kept absolute introspection URLs limited to `http` and `https` schemes.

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
