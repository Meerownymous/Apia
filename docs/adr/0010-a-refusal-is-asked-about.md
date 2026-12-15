---
status: accepted
---

# A refusal is asked about

Amended by [ADR-0020](0020-a-postgres-commit-owns-its-transaction.md): the commit opens and commits its transaction itself.
Amended by [ADR-0022](0022-a-commit-writes-on-the-reads-it-stands-on.md): a refusal that names no moved read is asked about too.

## Decision

A refused commit on Postgres is asked about. If another commit moved a read of the branch, the commit is Stale. If
every read still holds, the commit is tried again for up to thirty seconds. Then it ends in a `TimeoutException`,
as File does. A refusal is the `40001`, `40P01` or `23505` the database raised.

## Why

Serializable isolation refuses commits whose reads all hold. Eight commits of eight unrelated entities threw on
Postgres. Ram and File committed all eight.

## Consequences

- `PostgresCommit` makes one attempt and lets a refusal leave as an exception.
- `RetryingCommit` decorates it and decides what the refusal means.
- The commit owns its transaction, so Marten's retry cannot end it.
- The number of refusals bounds competing commits on Postgres. Each refusal costs one more read of the branch's reads.
- `RacingCommitTests` drives commits on disjoint entities.
- The suite bounds each Marten pool to fit the hundred clients of `postgres:16`.
