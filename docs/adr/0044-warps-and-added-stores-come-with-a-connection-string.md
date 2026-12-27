---
status: accepted
---

# Warps and added stores come with a connection string

Amended by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md): the noting scopes are handed to the warp.

## Decision

A Postgres memory composed from a connection string takes its warps as a function of the Marten store it composes. It
also takes the change staging stores whose entities it keeps beside its own.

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

A memory composed from a document store of one's own holds that store to the identities. Where Marten's id member
differs from the identity, or is missing, the first use of the entity throws `InvalidOperationException`.

## Why

A warp that reads Postgres took an `IDocumentStore`, and added stores came with the constructor that takes one. A
composer who wanted either built a Marten store and restated every identity in its mapping.

A missing mapping showed as Marten's `InvalidDocumentException`. A mapping with another member saved under one id and
looked up under another.

## Consequences

- `MemberNotingWarps` notes the id member and the index members of every entity a warp reads past its recall, ahead of
  its answer.
- The entities of added stores are laid out from the blueprints. `PostgresCommit` writes them in the commit's
  transaction.
- An identity that computes its id names no member and passes the check.
- Indexes on a store of one's own stay with that store.
- Amends [ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md).

## Measured

Release, macOS, Postgres 16 in Docker. A memory over a document store mapping `Post` to `PostId`. 400 commits of one
post each and 800 reads of one post by id, the median after 50, milliseconds, three memories each.

| | commit | read |
|---|---:|---:|
| without the check | 0,67–0,71 | 0,27–0,28 |
| with the check | 0,62–0,70 | 0,25–0,28 |
