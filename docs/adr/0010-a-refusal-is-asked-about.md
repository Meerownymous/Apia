---
status: accepted
---

# A refusal is asked about

A refused commit on Postgres is asked about. If another commit moved a read of the branch, the commit is
**Stale**. If every read still stands, the commit is tried again for up to thirty seconds and then ends
in a `TimeoutException`, as File does. A refusal is the `40001`, `40P01` or `23505` the database raised;
the commit owns its transaction so that Marten's retry cannot end it. Amended by
[ADR-0020](0020-a-postgres-commit-owns-its-transaction.md) and by
[ADR-0022](0022-a-commit-writes-on-the-reads-it-stands-on.md), where a refusal that names no moved read is
asked about too.

## Why

Serializable isolation refuses commits whose reads all stand: eight commits of eight unrelated
entities threw on Postgres where Ram and File committed all eight.

## Consequences

- `PostgresCommitStep` makes one attempt and lets a refusal leave as an exception. `RetryingCommitStep`
  decorates it and decides what the refusal means.
- Competing commits on Postgres are bounded by how often the database refuses. Each refusal costs one
  more read of the branch's reads.
- `RacingCommitTests` drives commits on disjoint entities. The suite bounds each Marten pool to fit
  `postgres:16`'s hundred clients.
