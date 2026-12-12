---
status: accepted
---

# A Postgres memory is composed from a connection string

`new PostgresMemory(connection, identities)` builds the Marten document store itself. An identity given as
a member is the one declaration of an id: Postgres reads the member from the expression the identities answer
([ADR-0031](0031-an-identity-reaches-a-backend-as-an-expression.md)) and makes it Marten's document id.
`RamMemory(identities)` and `FileMemory(directory, identities)` take the same identities.

Two forms declare it, over the same code:

```csharp
new PostgresMemory(connection,
    new EntityIdentities<Post>(post => post.PostId),
    new EntityIdentities<User>(user => user.UserId));

var identities = new EmptyIdentities().With<Post>(post => post.PostId).With<User>(user => user.UserId);
new PostgresMemory(connection, identities);
```

`EntityIdentities<T>` is an `IIdentities` holding one type, so identities of different types fit one list. The
short constructors take `params IIdentities[]` and join them, and `With<T>` joins the chain so far with one
more `EntityIdentities<T>`. Of two identities for a type, the later one holds. Each `EntityIdentities<T>` is one entry a
caller lists.

The connection string gets, wherever it names no value of its own:

| Setting | Value |
| --- | --- |
| `Maximum Pool Size` | 20 |
| `Max Auto Prepare` | 32 ([ADR-0021](0021-a-postgres-store-streams-and-saves-many-entities-at-once.md)) |

The commit turn is as wide as the pool. Marten keeps its own schema and creates and updates it as it does
by default; a second argument ahead of the identities names another schema. Policies of Marten's document tables
follow the warps: `new MemberIndexingPolicy<Like>(like => like.PostId)` indexes a member that conditions ask by.
Over 50 000 posts of 5 000 authors, `Matching` on the author takes 0,34 ms with the index and 11,5 ms without.
[ADR-0042](0042-an-index-stands-in-the-blueprint-beside-the-id.md) moves the index into the blueprint, and the
policies go.
Added stores and further Marten settings stay with the constructor that takes a document store. Warps come with a connection string
too ([ADR-0028](0028-a-blueprint-is-built-in-a-storage.md)).
[ADR-0043](0043-warps-and-added-stores-come-with-a-connection-string.md) brings added stores and warps made of the
Marten store to the connection string, and holds a document store of one's own to the identities.

## Why

Every id was declared twice, in the identities and in Marten's mapping, and the pool, the turn and the
prepared statements were tuned by hand.

## A hand-written identity

An `IIdentity<T>` written by hand names no member. A Postgres memory composed from a connection string
refuses a commit saving such a type with `InvalidOperationException`; Ram and File save it. Marten keeps a
document under one of its members, so under Marten's own convention an identity reading another member
would save under one id and be looked up under another.

Reads and removals of such an entity throw the same `InvalidOperationException`. An entity given no identity at
all is refused on every backend, as a save, a removal and a read alike: `No identity was given for Follow. Compose
the memory with an EntityBlueprint<Follow>.` A read of the wrong memory would otherwise answer as an empty one.
`IdentityVerifyingStores` holds the reads of every backend to it. A read of the id of all zeroes identifies nothing
([ADR-0014](0014-an-id-of-all-zeroes-identifies-nothing.md)) and answers `NotFound` for every entity, so a warp may ask
scopes for results that are no entities.

A member identity reads a member of the entity itself. `With` refuses every other expression with
`ArgumentException`, on every backend.

## The pool

Postgres 16 in Docker on macOS, `max_connections` 100, Release, turn as wide as the pool, units a second,
median of three runs (pool 5 one run, pool 30 the mean of two):

| Pool | 5 | 10 | 20 | 30 | 40 |
| --- | --- | --- | --- | --- | --- |
| Saves, 64 at once | 4 817 | 6 655 | 8 370 | 8 799 | 8 789 |
| Read, then commit, 64 at once | 3 290 | 4 536 | 5 519 | 5 271 | 4 876 |
| Read, then commit on 8 posts, 64 at once | 3 354 | 4 476 | 5 011 | 4 676 | 4 129 |
| Point reads, 64 at once | 12 399 | 17 503 | 22 746 | 24 016 | 24 430 |
| Point reads, 8 at once beside 64 commits | 5 619 | 5 735 | 4 965 | 4 154 | 3 492 |

A pool of 80 beside the pools of earlier runs ran the server out of connections.

## A commit creates its tables first

Marten creates a table on a connection of its own. With the turn as wide as the pool, every connection was
held by a commit waiting for that table: of 64 first commits at once, 5 failed at pool 2 and 40 at pool 20
and 40, with connection timeouts. `PostgresCommit` creates the tables before it takes its connection,
and all 64 commit at every width from 2 to 40.

This covers the types a memory keeps in its own document tables. An added store that writes a Marten
document of its own creates that table inside the commit: compose its turn one narrower than the pool, or
create the schema ahead.

## Consequences

- A query that reads while it streams holds two connections. The default pool carries 16 such queries at
  once; of 32, 21 ran into Npgsql's timeout. A pool of 40 carries 32. A query gathers its stream first, as
  `UserFeedQuery` does, or the connection string names a wider pool.
- A caller who names a `Maximum Pool Size` sets the turn with it.
- Each memory holds a pool of its own for the life of the process. A stock server's 100 connections serve four of them.
- Behind a pooler that keeps no prepared statements, the connection string says `Max Auto Prepare=0`.
- `PostgresMemoryTests` names how an entity without an id member answers, and `IdentifiedMemoryTests` how one
  without an identity does, on every backend.
- `PostgresMemoryTests` holds that first commits go through a turn as wide as the pool. It fails against
  f5b40cd.
- `IdentifiedMemoryTests` holds the short compositions to the same answers on every backend.
- Amends [ADR-0017](0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md): this composition
  sizes the turn from the connection string, having chosen the pool at the width commits ran best.
- Amends [ADR-0014](0014-an-id-of-all-zeroes-identifies-nothing.md): this composition configures Marten
  from the identities.
- Amends [ADR-0005](0005-every-backend-behaves-the-same.md) by the differences above, kept and named by
  tests.
- Amends [ADR-0003](0003-memory-is-constructed.md): identities also come as a list.
- A lookup is asked of the latest identity first and ends at the first that knows the type, since a memory
  may ask it on every operation. `JoinedIdentitiesTests` holds that.

## Considered Options

- Leave a hand-written identity to Marten's convention — the two disagree silently.
- Npgsql's own pool of 100 — one process takes a stock server whole.
- A turn one narrower than the pool, leaving a connection for the tables — a read or a stream can take it.
- A pool wider than the turn — two runs at pool 40 and turn 20 disagreed: 7 820 and 5 501 point reads a
  second beside commits, against 5 106 and 4 296 at pool 20, and 4 609 and 1 953 reads-then-commits against
  5 379 and 5 435.
