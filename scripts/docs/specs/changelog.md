[فارسی](changelog.fa.md)
# Scripts Spec Changelog

[English](./changelog.md) | [فارسی](./changelog.fa.md)

## 0.1.0 (2026-02-17)
- Initial scripts spec baseline completed.

## 0.2.0 (2026-02-24)
- Added NuGet Nexus topology governance (hosted + proxy + group).
- Added non-destructive repository ensure contract for NuGet automation.
- Standardized restore/build source expectation to Nexus group endpoint.

## 0.3.0 (2026-02-24)
- Added `nexus-image-retention` script contract for internal service image cleanup in Nexus.
- Added keep-latest semantic tag retention rules (default keep=2).
- Added dry-run + confirmation acceptance requirements for destructive image deletion.

## 0.3.1 (2026-02-24)
- Added mandatory pre-delete reporting before confirmation for Nexus image retention flow.
- Added mandatory post-execution reporting (deleted, not-deleted with reason, current semantic tags).

## 0.4.0 (2026-04-07)
- Added `catalog-cdc-test-insert` reusable script contract for sepidarDB CDC trigger testing.
- Added acceptance criteria for `--help`, `--dry-run`, and successful insert execution.

## 0.5.0 (2026-04-07)
- Updated `catalog-cdc-test-insert` flow to upload one image to MinIO before inserting one product row.
- Added MinIO endpoint/bucket/credential contract and single-image/single-product execution requirement.

## 0.6.0 (2026-04-07)
- Added `catalog-cdc-test-insert/smoke-test.sh` for one-command create-flow verification (queue purge + insert + publish/consume log checks).
- Added `catalog-cdc-test-available/available.sh` for reusable stock transition test (`0 -> +3` by default) with pre-uploaded MinIO image.
- Changed local-first MinIO default endpoint in CDC insert script to `http://localhost:9000`.

## 0.6.1 (2026-04-28)
- Added cleaner host-cleanup governance: destructive host-file cleanup must stay opt-in, documented, and restricted away from persistent service data.
- Added workspace resolution and dry-run acceptance requirements for cleaner host cleanup.

## 0.6.2 (2026-09-17)
- Fixed `verify-user/verify.sh`: it built its own SSH options (`-i`/`-u`) for its direct Identity `Send`/`Verify` calls, but never forwarded the same `-i`/`-u` values to its internal `otp-reader` sub-call. `otp-reader` then fell back to its own default SSH key, which does not exist for every operator, so it silently failed to read the OTP; `verify.sh`'s 1-second retry then re-sent the OTP well inside the 60-second rate-limit window, so the real failure was always masked by a generic `otp_rate_limited` error on the final attempt. `verify.sh` now passes `-u "$SSH_USER" -i "$SSH_KEY"` through to `otp-reader`.
- Verified end-to-end on `srv-nikplus-155`: `device-register/register.sh` completed a real Sepidar device registration for a new serial after this fix, immediately confirmed by CatalogService's live product endpoint returning `200` instead of the prior `401`.
