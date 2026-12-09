---
status: accepted
---

# A Postgres commit owns its transaction

A commit on Postgres opens its serializable transaction itself and hands it to the Marten session, and it
commits the transaction itself. Marten then has no transaction of its own to retry into, the writes land
only with the commit, and a refusal reaches `RetryingCommitStep` as the `40001` the database
raised. Amends [ADR-0010](0010-a-refusal-is-asked-about.md).

## Why

With the transaction Marten's own, a batch refused with `40001` was retried, the write landed, and the
commit then threw because the transaction had completed. `RetryingCommitStep` counted that as a refusal,
found the branch's own write, and answered **Stale**. Twenty rounds of eight concurrent commits, each
creating an id it had read as absent:

| Transaction | Committed per round | Refusals after which the own write stood |
| --- | --- | --- |
| Marten's | 2–5 of 8 | 95 of 95 "transaction has completed", 0 of 69 `40001` |
| The commit's | 8 of 8 | 0 of 307, every one a `40001` |

With the transaction Marten's, `RacingCommitTests.Commit_WritesNothing_WhenItReportsStale` found entities
stored by commits that answered Stale.

## Consequences

- `PostgresCommitStep` takes its connection from the store's database and enlists the session with
  `SessionOptions.ForTransaction`.
- `RetryingCommitStep` counts `40001`, `40P01` and `23505` as refusals.
- `RacingCommitTests` holds that disjoint commits all commit after reading what they write, that a stale
  commit writes nothing, and that two commits each writing what the other read end with one committed. The
  last fails with the commit at read committed, and holds the isolation the removed substitute test held.
- A commit opens a connection, so `PostgresBranchTests` holds the turn on a real database.

## Considered Options

- Tell from the database whether the commit's own write landed — a refusal then has two meanings to sort,
  and a version Marten assigns in a retry the step never sees.
- Turn Marten's retry off — with the old commit and `ConfigurePolly` emptied in the suite's store, every
  `RacingCommitTests` case passed, which places the cause in the retry. The store is the composition's,
  though, so each composition would have to remember it, and its pipeline serves every other session.
