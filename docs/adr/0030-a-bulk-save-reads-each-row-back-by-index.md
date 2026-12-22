---
status: accepted
---

# A bulk save reads each row back by index

Amended by [ADR-0065](0065-a-postgres-commit-reads-by-key.md): the commit rules scans out for its whole transaction.
Amended by [ADR-0079](0079-a-postgres-save-is-a-statement-of-apia.md): a save is a statement of Apia.

## Decision

A Postgres write of 64 or more saves queues `set local enable_seqscan = off` and `discard plans` ahead of the saves. It
queues `set local enable_seqscan to default` after them. All run in the batch of the write.

## Why

Marten's upsert function inserts a row and reads its version back by id. The connection keeps the plan of that read.

For a table analysed while empty or small, Postgres plans a sequential scan. The plan holds for the whole transaction,
so n saves scan a table that grows to n rows.

A young table is in this state: autovacuum analyses it once 50 rows changed.

## Consequences

- A connection that has just written in bulk plans its prepared statements anew at their next use.
- `PostgresStoreTests` holds that a write of a thousand posts adds no sequential scan.
- Amends [ADR-0021](0021-a-postgres-store-streams-and-saves-many-entities-at-once.md).

## Rejected

- `enable_seqscan` alone: Postgres keeps a cached plan across that setting, so a pooled connection scans on.
- `plan_cache_mode = force_custom_plan`: the read is planned for every row, 0,5 to 0,9 s for 50 000.
- An `insert … on conflict` of Apia's own: 0,09 to 0,17 s for 50 000, and Apia writes Marten's columns itself.

## Measured

`auto_explain` on Postgres 16 in Docker on macOS, 50 000 upserts in one transaction through a function shaped as
Marten's:

| Table before the commit | Plan of the read | Time |
| --- | --- | --- |
| Never analysed | Index Scan | 0,28 s |
| Analysed with 10 000 rows | Index Scan | 0,28 s |
| Analysed with 100 rows | Seq Scan | 28 s |
| Analysed while empty | Seq Scan | 28 s |

One commit through `PostgresMemory` in Release, before at `main` 5c1c210:

| Table before the commit | Posts | Before | After |
| --- | --- | --- | --- |
| Truncated | 5 000 | 37 ms | 38 ms |
| Truncated | 50 000 | 334 ms | 361 ms |
| Emptied and analysed | 5 000 | 420 ms | 40 to 130 ms |
| Emptied and analysed | 50 000 | 38 s | 0,5 to 1,5 s |
| 100 rows, analysed | 50 000 | 2,5 to 19 s | 0,4 to 0,8 s |

The sequential scan costs 1,8 to 4,3 in the plan, the primary key 8,2.
