---
status: accepted
---

# A bulk save reads each row back by index

A Postgres write of 64 or more saves queues `set local enable_seqscan = off` and `discard plans` ahead of
the saves, and `set local enable_seqscan to default` after them, all in the batch of the writing.

## Why

Marten's upsert function inserts a row and then reads its version back with `select … where id = docid`.
The connection keeps the plan of that read. For a table analysed while empty or small, Postgres plans a
sequential scan: it costs 1,8 to 4,3 there, against 8,2 for the primary key. The plan then holds for the
whole transaction, so n saves scan a table that grows to n rows.

This is the ordinary state of a young table, since autovacuum analyses a table once 50 rows of it have
changed. Autovacuum has no say while the commit runs, because its rows are uncommitted.

`auto_explain` on Postgres 16 in Docker on macOS, 50 000 upserts in one transaction through a function
shaped as Marten's:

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

## Consequences

- A connection that has just written in bulk plans its prepared statements anew at their next use.
- `PostgresStoreTests` holds that a write of a thousand posts adds no sequential scan: on a table analysed
  small, on a connection that had planned the read before, and on the session's path. All three fail
  against 5c1c210, and the second fails without `discard plans`.
- Amends [ADR-0021](0021-a-postgres-store-streams-and-saves-many-entities-at-once.md).

## Considered Options

- `enable_seqscan` alone: Postgres keeps a cached plan across a change of that setting, so a pooled
  connection scans on.
- `plan_cache_mode = force_custom_plan`: the read is planned for every row, 0,5 to 0,9 s for 50 000.
- An `insert … on conflict` of Apia's own in place of Marten's function: 0,09 to 0,17 s for 50 000, with
  no read at all. Apia would then write Marten's columns itself, and ADR-0021 chose the function so that
  every column is written as Marten writes it.
