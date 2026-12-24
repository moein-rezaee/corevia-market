[فارسی](./README.fa.md)

# Runtime Provider Validation

This directory contains the repository-local runner for the Corevia runtime provider contract.
The canonical implementation and rule source live in `corevia-standards/bin/corevia-runtime` and
`corevia-standards/patterns/runtime-provider-contract.validate/`.

The market repository keeps only its service manifest at `.corevia/runtime-providers.yaml` so the
same contract can be reused after services are split into separate repositories.

Run:

```sh
scripts/runtime-providers/corevia-runtime validate --manifest .corevia/runtime-providers.yaml --repo-root .
```

For live Consul/Vault readback, provide `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `VAULT_ADDR`, and
`VAULT_TOKEN`, then add `--live`.
