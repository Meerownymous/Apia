---
status: accepted
---

# A Postgres commit owns its transaction

Amended by [ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md): the batch has the `COMMIT`.

## Decision

A commit on Postgres opens its serializable transaction itself. It gives the transaction to the Marten session and
commits it itself. Marten then has no transaction of its own to retry into. A refusal reaches `RetryingCommit` as
the `40001` the database raised. This amends [ADR-0010](0010-a-refusal-is-asked-about.md).

## Why

With Marten's transaction, Marten retried a batch refused with `40001`, and the write landed. The commit then
threw. `RetryingCommit` found the branch's own write and answered Stale.

## Consequences

- `RetryingCommit` counts `40001`, `40P01` and `23505` as refusals.
- `DeadlockTransformOperation` goes out in every batch. It turns a deadlock into a `DBConcurrencyException`, which
  Marten lets pass.
- Commits write in one order: kinds of entities by name, rows by id as Postgres sorts `uuid`.
- Ahead of many saves or deletions, a commit locks every stored row it writes, in that order:
  `select … order by id for update`. Two commits on the same rows then wait for each other without a deadlock.
- A commit whose batch fails lets its connection forget its prepared statements. Before, the next commit there threw `26000`.

## Rejected

- Ask the database whether the commit's own write landed: a refusal then has two meanings.
- Turn Marten's retry off: every composition would have to remember it.

## Measured

`RacingCommitTests` found entities stored by commits that answered Stale. It now holds that a stale commit writes
nothing. `PostgresCommit` enlists the session with `SessionOptions.ForTransaction`.

Twenty rounds of eight concurrent commits, each creating an id it had read as absent:

| Transaction | Committed per round | Refusals after which the own write was stored |
| --- | --- | --- |
| Marten's | 2–5 of 8 | 95 of 95 "transaction has completed", 0 of 69 `40001` |
| The commit's | 8 of 8 | 0 of 307, every one a `40001` |

- A commit with `DeadlockTransformOperation`: 1,05 ms, against 1,03 ms without.
- Ten pairs of commits, each saving the 200 entities the other deletes: nine deadlocks in different orders, ten
  with the rows ordered alone. With the lock ahead Postgres detects none (`PostgresWriteOrderTests` reads `pg_stat_database.deadlocks`).
- A commit of 1000 saves and 500 deletions: 12–15 ms with the lock ahead, 10–16 ms before.
