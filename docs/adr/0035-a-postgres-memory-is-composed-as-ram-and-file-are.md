---
status: accepted
---

# A Postgres memory is composed as Ram and File are

Amended by [ADR-0060](0060-a-point-read-on-postgres-sends-one-command.md): the stores read by id through one session.
Amended by [ADR-0061](0061-a-postgres-memory-reads-on-a-replica.md): the recall may read a store of its own.

## Decision

`PostgresMemory` is an `AsMemory` over `AllStoredEntities` and `StoreMemorizing`, as `RamMemory` and `FileMemory` are.
Its stores are `WriteForbiddingPostgresStores`: each read runs in a Marten session of its own. A commit writes through
`PostgresStores` in the one transaction `PostgresCommit` opens.

## Why

A Postgres branch held one session over all its reads, and reads outside a branch opened one each. That took four
classes of their own.

A shared session spares nothing: Marten takes a pooled connection for each command and returns it.

## Consequences

- `PostgresBranch`, `PostgresBranches`, `PostgresEntities` and `AllPostgresEntities` are gone.
- `RetryingCommit` takes the stores it asks the reads of again.
- An added store is made for each read in that read's session, inside a branch as outside one.
- The stores a branch reads refuse `Write`, for a write belongs into the transaction of its commit.
  `WriteForbiddingPostgresStoresTests` holds that.

## Rejected

- One session for each branch: it measures the same and takes four classes more.

## Measured

Postgres 16 in Docker on macOS, Release, both compositions in one process, milliseconds an operation.

| Operation | One session a branch | One session a read |
| --- | --- | --- |
| Branch reading 50 by id | 19,55 | 19,78 |
| Read 5, save 1, commit | 3,13 | 3,16 |
| The same, 64 at once | 0,581 | 0,584 |
| Save 1, commit | 1,11 | 1,11 |
| Replace a blob, commit | 2,87 | 2,84 |
| Read 1, save 1, commit, 64 at once on one post | 0,656 | 0,679 |

A session costs 1 µs beside the 390 µs of a read. A read allocates 1,2 KB more.
