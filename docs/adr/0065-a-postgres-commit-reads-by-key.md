---
status: accepted
---

# A Postgres commit reads by key

## Decision

A Postgres commit queues `set local enable_seqscan = off` as the first command of its transaction. Every read in the
transaction then goes through a key: the version check of ADR-0022, the lock ahead of a bulk write, and the read back
in Marten's upsert function.

This amends [ADR-0030](0030-a-bulk-save-reads-each-row-back-by-index.md): the setting holds for the whole transaction.

## Why

Serializable Postgres notes what a transaction reads as a predicate lock. A scan of a table locks the whole table. Two
commits that each scan a table and each write a row there refuse one of them.

Marten's upsert function reads the saved row back by its id. A connection keeps the plan of that read. Planned while
the table fills one page, the read scans. The 64 revisions of a post fill one page after each `vacuum`.

A connection that planned while the revisions spread over more pages read by key. Its commits were refused far less.

## Consequences

- Each commit keeps only row and page locks. `PostgresCommitTests` holds that a commit over small, analysed tables
  locks no whole table.
- A store added to the memory reads by key in the commit too, wherever an index allows it.
- Commits stay serializable. Every guarantee of ADR-0020, ADR-0022 and ADR-0038 holds as before.

## Rejected

- Read committed: two commits could pass each other's reads ([ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md)).
- `discard plans` in each commit: every commit plans its statements anew.
- More revisions: the read back scans the table all the same.

## Measured

Release, macOS, Postgres 16 in Docker, 50 000 posts, eight writers, 3 s rounds. A second:

| Postgres | Before | After |
| --- | --- | --- |
| Commits of one new post | 2 159–2 250 | 6 078–6 958 |
| Rollbacks per post saved | 1,01–1,80 | 0,03–0,07 |
| Read a post, change it, commit | 1 527–1 633 | 4 123–4 685 |
| Rollbacks per change | 0,90–1,46 | 0,04 |

Predicate locks seen at once, before: up to six on the whole revision table. After: page locks on the keys alone.
