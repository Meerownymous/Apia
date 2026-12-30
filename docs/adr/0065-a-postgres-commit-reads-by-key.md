---
status: accepted
---

# A Postgres commit reads by key

## Decision

A Postgres commit queues `set local enable_seqscan = off` as the first command of its transaction. Every read in the
transaction then goes through a key: the version check of ADR-0022, the lock before a bulk write, and the read back in
Marten's upsert function.

This amends [ADR-0030](0030-a-bulk-save-reads-each-row-back-by-index.md): the setting now applies to the whole
transaction.

## Why

Serializable Postgres notes each read as a predicate lock. If a commit scans a table, it locks the whole table. If two
commits each scan a table and write a row there, Postgres refuses one.

Marten's upsert function reads the saved row back by its id. A connection keeps the plan of that read. If it planned
while the table filled only one page, the read is a scan. The 64 revisions of a post fill one page after each `vacuum`.

If a connection planned while the revisions were spread over more pages, it read by key. Its commits were refused far
less often.

## Consequences

- Each commit only takes row and page locks. `PostgresCommitTests` checks that a commit over small, analysed tables
  locks no whole table.
- A store added to the memory also reads by key in the commit, wherever an index allows it.
- Commits stay serializable. Every guarantee of ADR-0020, ADR-0022 and ADR-0038 holds as before.

## Rejected

- Read committed: two commits could miss each other's reads
  ([ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md)).
- `discard plans` in each commit: every commit would have to plan its statements again.
- More revisions: reading the row back scans the table anyway.

## Measured

Release, macOS, Postgres 16 in Docker, 50 000 posts, eight writers, 3 s rounds. Operations a second:

| Postgres | Before | After |
| --- | --- | --- |
| Commits of one new post | 2 159–2 250 | 6 078–6 958 |
| Rollbacks per post saved | 1,01–1,80 | 0,03–0,07 |
| Read a post, change it, commit | 1 527–1 633 | 4 123–4 685 |
| Rollbacks per change | 0,90–1,46 | 0,04 |

Predicate locks seen at the same time, before: up to six on the whole revision table. After: only page locks on the
keys.
