---
status: accepted
---

# A Postgres store streams its reads and saves many entities at once

Amended by [ADR-0022](0022-a-commit-writes-on-the-reads-it-stands-on.md): the version check goes in the write batch.
Amended by [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md): a memory from a connection string sets `Max Auto Prepare`.
Amended by [ADR-0030](0030-a-bulk-save-reads-each-row-back-by-index.md): a bulk save reads each row back by index.
Amended by [ADR-0079](0079-a-postgres-save-is-a-statement-of-apia.md): a save is a statement of Apia.

## Decision

`PostgresStore` gives `All` and `Matching` row by row through Marten's `ToAsyncEnumerable`. A write of many
entities goes out in bulk. Every column is written as Marten writes it.

| Write | Path |
| --- | --- |
| Under 64 saves | Marten's session |
| 64 saves or more | One queued statement per thousand entities. It runs Marten's own upsert function over `unnest`. |
| An upsert function that takes more than the document | Marten's session |
| An entity held per tenant | Marten's session |
| A Marten version with another upsert signature | Marten's session, correct and slower |

## Why

Two gaps to raw Npgsql were left: a commit of many entities, and a read that held every entity first. Marten's
`UnitOfWork.Add` runs `List.RemoveAll` over every queued operation, so storing n documents takes quadratic time.

## Consequences

- `ChunkUpsertOperation` queues the upsert statement, so Marten steps past the rows it answers with.
- Removals follow in [ADR-0026](0026-a-commit-removes-and-erases-many-entities-together.md).
- A write of 64 or more saves asks `pg_proc` for the upsert function's signature: one more round trip.

## Rejected

- Read the id through Marten's internal `IMartenSession.StorageFor<T>()`: a cast to Marten's implementation. The store takes the entity's `IIdentity`.
- Marten's `BulkInsertAsync`: it writes outside the session's transaction, ahead of the commit's decision.
- A threshold of one save: a small commit keeps every Marten feature on the session's path.

## Measured

Postgres 16 in Docker on macOS, one thread, `Post` documents. A round trip takes about 200 µs. Raw Npgsql runs the
statements Apia sends.

| Operation | Raw Npgsql | Apia |
| --- | --- | --- |
| Point reads a second | 4 388 | 4 357 |
| Read, then commit, a second | 1 219 | 887 |

Before is `main` at 791b5eb:

| Operation | Raw Npgsql | Apia before | Apia after |
| --- | --- | --- | --- |
| One commit of 1 000 posts | 54 ms | 38 ms | 13 ms |
| One commit of 5 000 posts | 84 ms | 243 ms | 37 ms |
| One commit of 20 000 posts | 195 ms | 1 771 ms | 176 ms |
| One commit of 50 000 posts | 433 ms | 3 744 ms | 365 ms |
| First of 50 000 posts from `All()` | | 111 ms | 3 ms |

- Heap growth halfway through `All()` over 50 000 posts: 19,5 MB before, 2,7 MB after.
- `Max Auto Prepare=32`, the default of a memory from a connection string: 4 970 point reads a second (+14 %), 936 read-then-commits a second (+6 %).
- Read, then commit, stays 27 % behind raw Npgsql: the commit asks the versions in a statement of its own.
