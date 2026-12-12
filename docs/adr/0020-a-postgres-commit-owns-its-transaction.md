---
status: accepted
---

# A Postgres commit owns its transaction

A commit on Postgres opens its serializable transaction itself and hands it to the Marten session, and it
commits the transaction itself. Marten then has no transaction of its own to retry into, the writes land
only with the commit, and a refusal reaches `RetryingCommit` as the `40001` the database
raised. Amends [ADR-0010](0010-a-refusal-is-asked-about.md).

## Why

With the transaction Marten's own, a batch refused with `40001` was retried, the write landed, and the
commit then threw because the transaction had completed. `RetryingCommit` counted that as a refusal,
found the branch's own write, and answered **Stale**. Twenty rounds of eight concurrent commits, each
creating an id it had read as absent:

| Transaction | Committed per round | Refusals after which the own write stood |
| --- | --- | --- |
| Marten's | 2–5 of 8 | 95 of 95 "transaction has completed", 0 of 69 `40001` |
| The commit's | 8 of 8 | 0 of 307, every one a `40001` |

With the transaction Marten's, `RacingCommitTests.Commit_WritesNothing_WhenItReportsStale` found entities
stored by commits that answered Stale.

## Consequences

- `PostgresCommit` takes its connection from the store's database and enlists the session with
  `SessionOptions.ForTransaction`.
- `RetryingCommit` counts `40001`, `40P01` and `23505` as refusals.
- Marten repeats a batch that failed with a deadlock inside the aborted transaction, and throws the `25P02`
  that comes of it. `DeadlockTransformOperation` goes out in every commit's batch and hands the deadlock
  on as a `DBConcurrencyException`, which Marten lets pass. Two commits, each deleting the many
  entities the other saves, threw without it, as `RacingCommitTests` holds. A commit takes 1,05 ms with it and 1,03 without.
- Commits write in one order: kinds of entities by name, and within one its rows by id in the order Postgres sorts
  `uuid` in, saves and deletions mixed. Where many saves or many deletions go out as a statement each, the commit first
  locks every stored row it writes, in that order, with `select … order by id for update`. Two commits that meet on the
  same rows wait for each other, and Postgres detects no deadlock between them; `PostgresWriteOrderTests` reads
  `pg_stat_database.deadlocks` of a database of its own to hold it. In different orders they locked each other out,
  and Postgres took a second to notice: each saving the 200 entities the other deletes, ten pairs of commits met nine
  deadlocks. Ordering the rows alone still met ten, since a deletion by `id = any(…)` locks in an order of its own. The
  lock ahead, read through the key, leaves a commit of 1000 saves and 500 deletions at 12–15 ms, where it took 10–16 ms.
- A commit whose batch fails lets its connection forget every statement it has prepared. Npgsql counts a
  statement as prepared whose batch failed between two rows, and the next commit on that connection then
  threw `26000`, which the racing managers of `examples/ResourcePlanning.Tests` found.
- `RacingCommitTests` holds that disjoint commits all commit after reading what they write, that a stale
  commit writes nothing, and that two commits each writing what the other read end with one committed. The
  last fails with the commit at read committed, and holds the isolation the removed substitute test held.
- A commit opens a connection, so `PostgresMemoryTests` holds the turn on a real database.

## Considered Options

- Tell from the database whether the commit's own write landed — a refusal then has two meanings to sort,
  and a version Marten assigns in a retry the step never sees.
- Turn Marten's retry off — with the old commit and `ConfigurePolly` emptied in the suite's store, every
  `RacingCommitTests` case passed, which places the cause in the retry. The store is the composition's,
  though, so each composition would have to remember it, and its pipeline serves every other session.
