---
status: accepted
---

# A Postgres commit goes out with its batch

Amended by [ADR-0067](0067-a-postgres-connection-goes-back-unreset.md): a connection goes back unreset.
Amended by [ADR-0069](0069-postgres-commits-that-wait-together-write-as-one.md): commits that wait together write as one.
Amended by [ADR-0079](0079-a-postgres-save-is-a-statement-of-apia.md): a bulk write keeps its prepared statements.

## Decision

On Postgres the `COMMIT` is the last command of the batch that has the writes. A commit then costs one round trip.

- The database compares the versions of the reads. A moved read sets `apia.moved_read` for the transaction.
- `BatchCommittingTransformOperation` asks that setting ahead of the `COMMIT` and fails the batch where a read moved.
- A session that Marten has a say in after the batch commits in a round trip of its own, as before
  (`IsDecidedByTheDatabase`). Optimistic concurrency, revisions, foreign keys and listeners are such cases.

This amends [ADR-0020](0020-a-postgres-commit-owns-its-transaction.md) and
[ADR-0022](0022-a-commit-writes-on-the-reads-it-stands-on.md).

## Why

Most of a commit is the way to the database. Its commands ran for a third of a millisecond, and the commit took more
than one.

## Consequences

- Marten sends a failed batch once. Before, it sent it four times into an aborted transaction.
- A failure that no other commit caused throws `InvalidOperationException` with Postgres' own message.
- A refused commit keeps the prepared statements of its connection. A bulk write still gives them up, for Npgsql
  loses count where a batch fails between two rows.
- A Stale commit names every moved read, as before.

## Rejected

- A check of the reads in the process: the transaction waits for it.
- No reset of a pooled connection: an added store may leave settings behind.
- Read committed isolation: two commits could pass each other's reads.

## Measured

20 000 likes, 2 s each, Release, macOS, median of three runs that alternate between before (58ef142) and after. A second:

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
| 8 writers beside 8 point readers, commits then reads | 1 653, 5 581 | 2 179, 5 804 |
| 8 counts of their likes | 580 | 596 |
| 8 writers beside 8 counts, commits then counts | 854, 370 | 953, 338 |

Profile of a commit by one writer, from the log of Postgres: the commands take 0,1 ms, the `COMMIT` 0,2 ms, and the whole
commit 1,1 ms. Raw Npgsql with the same commands, a second:

| Raw Npgsql | 1 writer | 8 writers | 64 writers |
| --- | --- | --- | --- |
| `COMMIT` in a round trip of its own | 903 | 3 489 | 4 243 |
| The same, no reset of the connection | 903 | 3 705 | 4 829 |
| `COMMIT` in the batch, no reset | 1 702 | 6 058 | 7 253 |

- Prepared statements given up at each refusal: 2 965 commits a second at 64 writers, against 4 130 kept.
- A commit that read nothing committed as fast serializable as at read committed: 8 816 against 8 884 a second at eight
  writers, on f4028200 ([#86](https://github.com/Meerownymous/Apia/issues/86#issuecomment-7827353702)).
