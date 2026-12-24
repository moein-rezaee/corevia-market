[فارسی](overview.fa.md)
# Scripts Overview Spec

[English](./overview.md) | [فارسی](./overview.fa.md)

- Scope: build/deploy/cleaner/verification helper scripts.
- Scripts must be English in code/output, documented, and predictable.
- Remote operations must be explicit and safe-by-default.
- Cleanup workflows must be opt-in for destructive host-file actions and must protect persistent service data.
- NuGet workflows must support Nexus hosted + proxy + group topology.
- NuGet restore defaults must point to the Nexus group repository for proxy caching.
- Nexus image lifecycle workflows must support internal service image retention with keep-latest policy.

Last Updated: 2026-04-28
