---
status: accepted
---

# A Postgres memory is composed like Ram and File

Amended by [ADR-0060](0060-a-point-read-on-postgres-sends-one-command.md): the stores read by id through one session.
Amended by [ADR-0061](0061-a-postgres-memory-reads-on-a-replica.md): the recall may read from a store of its own.

## Decision

`PostgresMemory` is an `AsMemory` over `AllStoredEntities` and `StoreMemorizing`, like `RamMemory` and `FileMemory`. Its
stores are `WriteForbiddingPostgresStores`: each read runs in its own Marten session. A commit writes through
`PostgresStores`, in the one transaction that `PostgresCommit` opens.

## Why

A Postgres branch used one session for all its reads, and each read outside a branch opened its own. That took four
extra classes.

A shared session saves nothing: Marten takes a pooled connection for each command and returns it.

## Consequences

- `PostgresBranch`, `PostgresBranches`, `PostgresEntities` and `AllPostgresEntities` are gone.
- `RetryingCommit` takes the stores that it repeats the reads on.
- An added store is created for each read, in the session of that read. This is the same inside and outside a branch.
- The stores that a branch reads from refuse `Write`, because a write belongs in the transaction of its commit.
  `WriteForbiddingPostgresStoresTests` checks that.

## Rejected

- One session for each branch: it is just as fast and takes four more classes.

## Measured

Postgres 16 in Docker on macOS, Release, both compositions in one process, milliseconds per operation.

| Operation | One session per branch | One session per read |
| --- | --- | --- |
| Branch reading 50 by id | 19,55 | 19,78 |
| Read 5, save 1, commit | 3,13 | 3,16 |
| The same, 64 at once | 0,581 | 0,584 |
| Save 1, commit | 1,11 | 1,11 |
| Replace a blob, commit | 2,87 | 2,84 |
| Read 1, save 1, commit, 64 at once on one post | 0,656 | 0,679 |

A session costs 1 µs, and a read takes 390 µs. A read allocates 1,2 KB more.
