---
status: accepted
---

# A Postgres commit holds its own transaction

A Postgres commit opens its connection, begins its serializable transaction and commits it itself. Its Marten
session is enlisted in that transaction and leaves the transaction's end to the commit.

## Why

Postgres refuses a serializable transaction at its `COMMIT` as often as at a statement. With the session owning the
transaction, Marten's resilience pipeline answered a refused `COMMIT` by running the batch again on a connection whose
transaction had ended, so the statements committed one by one and the second `COMMIT` threw. The branch then read its
own write as another's and reported **Stale** over a write that had landed: of eight branches renaming eight users,
one to four a round reported Stale, and all eight renames stood.

Holding the transaction makes the commit's own `COMMIT` the one thing that makes the write real. A batch Marten runs
again runs in the refused transaction and fails with it.

Disjoint commits of one type, back to back on one machine, commits a second over three runs:

| Writers | Session owns the transaction | Commit holds the transaction |
| --- | --- | --- |
| 1 | 197–276 | 323–524 |
| 8 | 368–420 | 495–673 |
| 32 | 404–448 | 532–984 |

## Consequences

- `RacingCommitTests` holds that branches reading distinct entities of one type by id all commit.
- A statement failing in a refused transaction (`25P02`) counts as a refusal for ADR-0010.
- Implements [ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md)'s serializable transaction of its own.

## Considered Options

- Beginning the session's transaction early (`BeginTransactionAsync`) — Marten still ends it, and refused writes
  still landed.
- Configuring Marten's retries — the store belongs to the application.
