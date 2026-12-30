---
status: accepted
---

# Every backend behaves the same for a use case

Amended by [ADR-0074](0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md): an entity may allow a condition
outside the language.

## Decision

If a use case is green on Ram, it is green on File and Postgres too. Every difference is a defect. A File commit is
atomic across entities. Apia has its own condition language, the subset that every backend can translate. A condition
outside it fails the same way on every backend. In a test, you can wrap any backend in a verifying memory. It asks every
query twice and fails if the answers differ ([ADR-0040](0040-a-verifying-memory-asks-each-query-twice.md)).

## Why

Ram ran a `Matching` condition in process, while Postgres left the translation to Marten. A condition that Marten
couldn't translate passed in tests and threw in production.

## Consequences

- Ram refuses some conditions that it could run.
- Apia defines and extends the condition language.
- We closed these differences later: [ADR-0014](0014-an-id-of-all-zeroes-identifies-nothing.md),
  [ADR-0015](0015-a-conditions-times-reach-a-backend-without-a-zone.md),
  [ADR-0041](0041-a-read-streams-entities-in-the-order-of-their-ids.md),
  [ADR-0042](0042-a-memory-takes-the-texts-every-backend-keeps.md).
- Two differences remain, and a test names each of them.
- A Postgres memory composed from a connection string behaves differently if an id is computed
  ([ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md)).
- Each memory of one `RamTheoryMemory` starts empty. Memories of the same directory or schema share their entities
  ([ADR-0032](0032-what-only-tests-use-stands-in-apia-test-shared.md)).

## Rejected

- One API with documented guarantees per backend: everyone who writes a use case would have to know the table of
  differences.
