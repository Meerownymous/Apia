---
status: accepted
---

# Every backend behaves the same for a use case

Amended by [ADR-0074](0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md): an entity may allow a condition outside
the language.

## Decision

A use case that is green on Ram is green on File and Postgres. Every difference is a defect. File is atomic across
entities. Apia owns its condition language, the subset every backend translates. A condition outside it fails the
same way on every backend. In a test, a verifying memory around any backend asks every query twice and fails where
the answers differ ([ADR-0040](0040-a-verifying-memory-asks-each-query-twice.md)).

## Why

Ram ran a `Matching` condition in process. Postgres had Marten translate it. A condition Marten could not translate
passed in tests and threw in production.

## Consequences

- Ram refuses some conditions it could run.
- Apia defines and extends the condition language.
- Later differences closed here: [ADR-0014](0014-an-id-of-all-zeroes-identifies-nothing.md),
  [ADR-0015](0015-a-conditions-times-reach-a-backend-without-a-zone.md),
  [ADR-0041](0041-a-read-streams-entities-in-the-order-of-their-ids.md),
  [ADR-0042](0042-a-memory-takes-the-texts-every-backend-keeps.md).
- Two differences remain, each named by a test.
- A Postgres memory composed from a connection string answers differently for a computed id
  ([ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md)).
- Each memory of one `RamTheoryMemory` starts empty. Memories of one directory or schema share their entities
  ([ADR-0032](0032-what-only-tests-use-stands-in-apia-test-shared.md)).

## Rejected

- One API with documented guarantees per backend: the author of a use case would need the table of differences.
