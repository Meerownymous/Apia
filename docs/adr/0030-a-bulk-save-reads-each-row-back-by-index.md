---
status: accepted
---

# A bulk save reads each row back by index

Amended by [ADR-0065](0065-a-postgres-commit-reads-by-key.md): the commit turns sequential scans off for its whole
transaction.
Amended by [ADR-0079](0079-a-postgres-save-is-a-statement-of-apia.md): a save is Apia's own statement.

## Decision

A Postgres write of 64 or more saves queues `set local enable_seqscan = off` and `discard plans` before the saves. After
them, it queues `set local enable_seqscan to default`. All of it runs in the batch of the write.

## Why

Marten's upsert function inserts a row and then reads its version by id. The connection keeps the plan of that read.

If a table was analysed while it was empty or small, Postgres plans a sequential scan. It keeps the plan for the whole
transaction, so each of n saves scans a table that grows to n rows.

A new table easily gets into this state, because autovacuum analyses it once 50 rows have changed.

## Consequences

- After a bulk write, a connection plans each prepared statement again when it is next used.
- `PostgresStoreTests` checks that a write of a thousand posts adds no sequential scan.
- This amends [ADR-0021](0021-a-postgres-store-streams-and-saves-many-entities-at-once.md).

## Rejected

- Only `enable_seqscan`: Postgres keeps a cached plan when this setting changes, so a pooled connection keeps scanning.
- `plan_cache_mode = force_custom_plan`: the read is planned again for every row, 0,5 to 0,9 s for 50 000.
- Apia's own `insert … on conflict`: 0,09 to 0,17 s for 50 000, but Apia would have to write Marten's columns itself.

## Measured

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
