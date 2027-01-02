---
status: accepted
---

# A Postgres commit reads by key

## Decision

A Postgres commit queues `set local enable_seqscan = off` as the first command of its transaction. Every read in the
transaction then goes through a key: the version check of [ADR-0022](0022-a-commit-writes-on-the-reads-it-stands-on.md),
the lock before a bulk write, and the read back in Marten's upsert function.

If that function saves 64 entities or more, the commit also queues `discard plans` before them.

## Why

Serializable Postgres notes each read as a predicate lock. If a commit scans a table, it locks the whole table. If two
commits each scan a table and write a row there, Postgres refuses one.

Where Marten's function saves ([ADR-0079](0079-a-postgres-save-is-a-statement-of-apia.md)), it reads each row back by
its id. A connection keeps the plan of that read. If it planned while the table was empty or small, the read is a scan.
Each of n saves then scans a table that grows to n rows.

## Consequences

- Each commit only takes row and page locks, which `PostgresCommitTests` checks.
- A store added to the memory also reads by key in the commit, wherever an index allows it.
- After `discard plans`, a connection plans each prepared statement again when it is next used.

## Rejected

- Read committed: two commits could miss each other's reads
  ([ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md)).
- `discard plans` in each commit: every commit would have to plan its statements again.
- `plan_cache_mode = force_custom_plan`: the read is planned again for every row, 0,5 to 0,9 s for 50 000.
- More revisions: reading the row back scans the table anyway.

## Measured

With Marten's function for every save:

Release, macOS, Postgres 16 in Docker, 50 000 posts, eight writers, 3 s rounds. Operations a second:

| Postgres | Before | After |
| --- | --- | --- |
| Commits of one new post | 2 159–2 250 | 6 078–6 958 |
| Rollbacks per post saved | 1,01–1,80 | 0,03–0,07 |
| Read a post, change it, commit | 1 527–1 633 | 4 123–4 685 |
| Rollbacks per change | 0,90–1,46 | 0,04 |

Predicate locks seen at the same time, before: up to six on the whole revision table. After: only page locks on the
keys.

### `discard plans` before a bulk save

`auto_explain` on Postgres 16 in Docker on macOS, 50 000 upserts in one transaction through a function built like
Marten's:

| Table before the commit | Plan of the read | Time |
| --- | --- | --- |
| Never analysed | Index Scan | 0,28 s |
| Analysed with 10 000 rows | Index Scan | 0,28 s |
| Analysed with 100 rows | Seq Scan | 28 s |
| Analysed while empty | Seq Scan | 28 s |

One commit through `PostgresMemory` in Release. Before is `main` at 5c1c210:

| Table before the commit | Posts | Before | After |
| --- | --- | --- | --- |
| Truncated | 5 000 | 37 ms | 38 ms |
| Truncated | 50 000 | 334 ms | 361 ms |
| Emptied and analysed | 5 000 | 420 ms | 40 to 130 ms |
| Emptied and analysed | 50 000 | 38 s | 0,5 to 1,5 s |
| 100 rows, analysed | 50 000 | 2,5 to 19 s | 0,4 to 0,8 s |

In the plan, the sequential scan costs 1,8 to 4,3, and the primary key costs 8,2.
