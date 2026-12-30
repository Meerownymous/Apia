---
status: accepted
---

# A Postgres commit owns its transaction

Amended by [ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md): the batch contains the `COMMIT`.

## Decision

A commit on Postgres opens its serializable transaction itself, gives it to the Marten session, and commits it itself.
So Marten has no transaction of its own in which it could retry. A refusal reaches `RetryingCommit` as the `40001` that
the database raised. This amends [ADR-0010](0010-a-refusal-is-asked-about.md).

## Why

When Marten owned the transaction, it retried a batch that was refused with `40001`, and the write went through. The
commit then threw. `RetryingCommit` found the branch's own write and answered Stale.

## Consequences

- `RetryingCommit` treats `40001`, `40P01` and `23505` as refusals.
- `DeadlockTransformOperation` is part of every batch. It turns a deadlock into a `DBConcurrencyException`, which Marten
  doesn't retry.
- All commits write in the same order: kinds of entities by name, rows by id as Postgres sorts `uuid`.
- Before many saves or deletions, a commit locks every stored row it writes, in that order:
  `select … order by id for update`. Two commits on the same rows then wait for each other without a deadlock.
- If the batch of a commit fails, its connection forgets its prepared statements. Before, the next commit on that
  connection threw `26000`.

## Rejected

- Ask the database whether the commit's own write went through: a refusal would then have two meanings.
- Turn Marten's retry off: every composition would have to remember it.

## Measured

`RacingCommitTests` found entities that were stored although their commit answered Stale. It now checks that a stale
commit writes nothing. `PostgresCommit` enlists the session with `SessionOptions.ForTransaction`.

Twenty rounds of eight concurrent commits. Each creates an id that it had read as absent:

| Transaction | Committed per round | Refusals after which the commit's own write was stored |
| --- | --- | --- |
| Marten's | 2–5 of 8 | 95 of 95 "transaction has completed", 0 of 69 `40001` |
| The commit's | 8 of 8 | 0 of 307, every one a `40001` |

- A commit with `DeadlockTransformOperation`: 1,05 ms, against 1,03 ms without.
- Ten pairs of commits, each saving the 200 entities that the other deletes, had nine deadlocks in different orders.
  With only the rows ordered, they had ten. If the rows are locked first, Postgres detects none
  (`PostgresWriteOrderTests` reads `pg_stat_database.deadlocks`).
- A commit of 1000 saves and 500 deletions: 12–15 ms with the lock first, 10–16 ms before.
