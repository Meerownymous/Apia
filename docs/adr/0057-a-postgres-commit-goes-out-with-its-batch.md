---
status: accepted
---

# A Postgres commit is sent with its batch

Amended by [ADR-0067](0067-a-postgres-connection-goes-back-unreset.md): a connection goes back unreset.
Amended by [ADR-0069](0069-postgres-commits-that-wait-together-write-as-one.md): commits that wait together write as
one.
Amended by [ADR-0079](0079-a-postgres-save-is-a-statement-of-apia.md): a bulk write keeps its prepared statements.

## Decision

On Postgres, the `COMMIT` is the last command of the batch with the writes. So a commit costs one round trip.

- The database compares the versions of the reads. If a read moved, it sets `apia.moved_read` for the transaction.
- `BatchCommittingTransformOperation` checks that setting before the `COMMIT` and fails the batch if a read moved.
- If Marten still has a say after the batch, the session commits in a separate round trip. `IsDecidedByDatabase` finds
  such cases: optimistic concurrency, revisions, foreign keys and listeners.

This amends [ADR-0020](0020-a-postgres-commit-owns-its-transaction.md) and
[ADR-0022](0022-a-commit-writes-on-the-reads-it-stands-on.md).

## Why

Most of a commit is the way to the database. Its commands ran for a third of a millisecond, but the commit took more
than one.

## Consequences

- Marten sends a failed batch once. Before, it sent it four times into an aborted transaction.
- If a commit fails and no other commit caused it, it throws `InvalidOperationException` with Postgres' own message.
- A refused commit keeps the prepared statements of its connection. A bulk write gives them up, because Npgsql loses
  count if a batch fails between rows.
- A Stale commit names every moved read.

## Rejected

- Checking the reads in the process: the transaction waits for it.
- Not resetting a pooled connection: an added store may leave settings behind.
- Read committed isolation: two commits could miss each other's reads.

## Measured

Operations a second, 20 000 likes, 2 s each, Release, macOS. Median of three runs that alternate between before
(58ef142) and after:

| Postgres | Before | After |
| --- | --- | --- |
| 1 writer | 820 | 1 248 |
| 8 writers | 2 512 | 3 884 |
| 64 writers | 2 547 | 3 412 |
| 8 writers that change entities | 2 679 | 3 780 |
| 1 writer, read-change-commit | 578 | 775 |
| 8 writers, read-change-commit | 2 069 | 2 481 |
| 1 point reader | 2 108 | 2 079 |
| 8 point readers | 9 162 | 9 453 |
| 8 writers and 8 point readers, commits then reads | 1 653, 5 581 | 2 179, 5 804 |
| 8 counts of their likes | 580 | 596 |
| 8 writers and 8 counts, commits then counts | 854, 370 | 953, 338 |

We profiled a commit by one writer with the log of Postgres. The commands take 0,1 ms, the `COMMIT` 0,2 ms, and the
whole commit 1,1 ms. Commits a second with raw Npgsql and the same commands:

| Raw Npgsql | 1 writer | 8 writers | 64 writers |
| --- | --- | --- | --- |
| `COMMIT` in a separate round trip | 903 | 3 489 | 4 243 |
| The same, no reset of the connection | 903 | 3 705 | 4 829 |
| `COMMIT` in the batch, no reset | 1 702 | 6 058 | 7 253 |

- If each refusal gives up the prepared statements, 64 writers reach 2 965 commits a second. If it keeps them, they
  reach 4 130.
- For a commit that read nothing, serializable is as fast as read committed. Eight writers reached 8 816 against 8 884 a
  second, on f4028200 ([#86](https://github.com/Meerownymous/Apia/issues/86#issuecomment-7827353702)).
