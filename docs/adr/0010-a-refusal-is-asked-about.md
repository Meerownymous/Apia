---
status: accepted
---

# Apia checks the reads again after Postgres refuses a commit

Amended by [ADR-0020](0020-a-postgres-commit-owns-its-transaction.md): the commit opens and commits its transaction itself.
Amended by [ADR-0022](0022-a-commit-writes-on-the-reads-it-stands-on.md): Apia also checks the reads if the refusal
names no changed read.

## Decision

When Postgres refuses a commit, Apia checks the branch's reads again. If another commit changed one of them, the commit
is Stale. If every read still holds, Apia tries the commit again for up to thirty seconds. After that it throws a
`TimeoutException`, as File does. A refusal is a `40001`, `40P01` or `23505` from the database.

## Why

Serializable isolation sometimes refuses a commit although all its reads still hold. On Postgres, eight commits of eight
unrelated entities threw. Ram and File committed all eight.

## Consequences

- `PostgresCommit` tries once and throws an exception if it is refused.
- `RetryingCommit` decorates it and decides what the refusal means.
- The commit owns its transaction, so Marten's retry can't end it.
- Refusals limit how well competing commits perform on Postgres. After each refusal, the branch's reads are read once
  more.
- `RacingCommitTests` runs commits on entities that have nothing to do with each other.
- The test suite limits each Marten pool, so all of them fit into the hundred clients of `postgres:16`.
