---
status: accepted
---

# A Postgres memory from a connection string takes warps and added stores

Amended by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md): the warp gets the noting scopes.

## Decision

If you compose a Postgres memory from a connection string, you pass its warps as a function of the Marten store it
composes. You can also pass change staging stores, and the memory keeps their entities next to its own.

```csharp
new PostgresMemory(
    connection,
    "shop",
    documents =>
        new PostgresUserFeedWarp(documents)
            .AsWarps(),
    new AsChangeStagingStores<IDocumentSession, AuditEntry>(session => new AuditStore(session)),
    new ShopBlueprint());
```

If you compose a memory from your own document store, the memory checks that store against the identities. If Marten's
id member is missing or differs from the identity, the first use of the entity throws `InvalidOperationException`.

## Why

A warp that reads Postgres needs an `IDocumentStore`, and only the constructor that takes one accepted added stores. If
you wanted either, you had to build a Marten store and repeat every identity in its mapping.

A missing mapping showed up as Marten's `InvalidDocumentException`. If a mapping used another member, entities were
saved under one id and looked up under another.

## Consequences

- `MemberNotingWarps` notes the id member and the index members of every entity that a warp reads past its recall. It
  does so before the warp answers.
- The tables for the entities of added stores follow the blueprints. `PostgresCommit` writes them in the commit's
  transaction.
- An identity that computes its id names no member and passes the check.
- If you bring your own store, its indexes are defined there.
- Amends [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md).

## Measured

Release, macOS, Postgres 16 in Docker. The memory uses a document store that maps `Post` to `PostId`. 400 commits of one
post each and 800 reads of one post by id. Medians after the first 50, in milliseconds, three memories each.

| | commit | read |
|---|---:|---:|
| without the check | 0,67–0,71 | 0,27–0,28 |
| with the check | 0,62–0,70 | 0,25–0,28 |
