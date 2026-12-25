---
status: accepted
---

# A Postgres memory is composed from a connection string

Amended by [ADR-0031](0031-an-identity-reaches-a-backend-as-an-expression.md): Postgres reads the id member from an
expression.

Amended by [ADR-0033](0033-a-memory-is-composed-of-blueprints.md): a memory takes blueprints.

Amended by [ADR-0043](0043-an-index-stands-in-the-blueprint-beside-the-id.md): indexes stand in the
blueprint.

Amended by [ADR-0044](0044-warps-and-added-stores-come-with-a-connection-string.md): warps and added stores come with
the connection string.

Amended by [ADR-0076](0076-an-entity-is-stored-under-its-full-name.md): tables carry a digest.

Amended by [ADR-0067](0067-a-postgres-connection-goes-back-unreset.md): warps read through a pool of their own.

## Decision

`new PostgresMemory(connection, identities)` builds the Marten document store itself. An identity given as a member
declares the id once: Postgres makes that member Marten's document id.

```csharp
new PostgresMemory(connection,
    new EntityIdentities<Post>(post => post.PostId),
    new EntityIdentities<User>(user => user.UserId));
```

Where the connection string names no value, the pool is 20 and `Max Auto Prepare` is 32. The commit turn is as wide as
the pool. `PostgresCommit` creates its tables before it takes its connection.

## Why

Every id was declared twice, in identities and Marten's mapping. The pool and the turn were tuned by hand.
Commits waiting for a new table held every connection of the pool.

## Consequences

- A hand-written `IIdentity<T>` names no member. This memory refuses it with `InvalidOperationException`; Ram and File
  save it.
- A query that reads while it streams holds two connections. The default pool carries 16 such queries.
- Memories hold a pool, `PostgresContents` from a connection string another: stock servers carry four pools.
- Behind a pooler without prepared statements: `Max Auto Prepare=0`.
- Amends [ADR-0003](0003-memory-is-constructed.md), [ADR-0005](0005-every-backend-behaves-the-same.md),
  [ADR-0014](0014-an-id-of-all-zeroes-identifies-nothing.md) and
  [ADR-0017](0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md).

## Rejected

- A hand-written identity under Marten's convention: the two disagree silently.
- Npgsql's own pool of 100: one process takes a stock server whole.
- A turn one narrower than the pool: a read can take the spare connection.

## Measured

Postgres 16 in Docker on macOS, `max_connections` 100, Release, turn as wide as the pool. Units a second, median of
three runs (pool 5 one run, pool 30 the mean of two).

| Pool | 5 | 10 | 20 | 30 | 40 |
| --- | --- | --- | --- | --- | --- |
| Saves, 64 at once | 4 817 | 6 655 | 8 370 | 8 799 | 8 789 |
| Read, then commit, 64 at once | 3 290 | 4 536 | 5 519 | 5 271 | 4 876 |
| Read, then commit on 8 posts, 64 at once | 3 354 | 4 476 | 5 011 | 4 676 | 4 129 |
| Point reads, 64 at once | 12 399 | 17 503 | 22 746 | 24 016 | 24 430 |
| Point reads, 8 at once beside 64 commits | 5 619 | 5 735 | 4 965 | 4 154 | 3 492 |

- 64 first commits at once: 5 failed at pool 2, 40 at pool 20 and 40. With the tables created first, all commit at
  every width from 2 to 40.
- 32 queries that read while they stream: 21 timed out at pool 20; pool 40 carries all.
- `Matching` on the author over 50 000 posts of 5 000 authors: 0,34 ms with an index, 11,5 ms without.
