---
status: accepted
---

# Every backend behaves the same for a use case

A use case green in RAM is green on File and Postgres, and every divergence is a defect. File is atomic across entity types. Apia owns its condition language, the subset every backend translates; a condition outside it fails the same way on every backend. A test puts a verifying memory around any backend, which then asks every query twice and fails when the answers differ ([ADR-0040](0040-a-verifying-memory-asks-each-query-twice.md)).

## Why

RAM ran a `Matching` condition in process while Postgres had Marten translate it, so an untranslatable condition passed in tests and threw in production.

## Considered Options

- Same API with documented per-backend guarantees — the use-case author would have to know the table of differences.

## Consequences

- RAM refuses some conditions it could run.
- The condition language is Apia's to define and extend.
- Later divergences closed under this ADR: [ADR-0014](0014-an-id-of-all-zeroes-identifies-nothing.md), [ADR-0015](0015-a-conditions-times-reach-a-backend-without-a-zone.md), [ADR-0041](0041-a-read-streams-entities-in-the-order-of-their-ids.md), [ADR-0042](0042-a-memory-takes-the-texts-every-backend-keeps.md).
- Kept and named by tests: a Postgres memory composed from a connection string maps the ids given as
  members, and [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md) states where an
  entity whose id is computed answers differently.
- Kept and named by a test: each memory of one `RamStorage` starts empty, where memories of one directory or
  schema share their entities ([ADR-0028](0028-a-blueprint-is-built-in-a-storage.md)).
