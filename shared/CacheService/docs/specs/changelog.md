[فارسی](changelog.fa.md)
# Change Log

## 2026-06-18
- Added `ICacheService.TrySetAsync<T>` as the atomic create-if-absent contract.
- Implemented Redis provider semantics through `SET NX` with TTL.
- Added Memory provider parity for local/test use while documenting that Redis is required for distributed runtime guarantees.
- Bumped CacheExtension package/runtime metadata to `1.1.0`.

## 2026-09-06
- Added in-process single-flight coordination for concurrent snapshot fetches, preventing duplicate upstream calls when a cache entry is cold.
- Preserved per-caller cancellation while allowing the shared fetch to complete for remaining callers.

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
