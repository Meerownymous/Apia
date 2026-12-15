---
status: accepted
---

# Warps and added stores come with a connection string

A Postgres memory composed from a connection string takes its warps as a function of the Marten store it composes,
and the change staging stores whose entities it keeps beside its own:

```csharp
new PostgresMemory(
    connection,
    "shop",
    documents => new EmptyWarps().With(new PostgresUserFeedWarp(documents)),
    new EmptyChangeStagingStores<IDocumentSession>().With(session => new AuditStore(session)),
    new ShopBlueprint());
```

A memory composed from a document store of one's own holds that store to the identities: at the first use of an
entity it reads the id member of Marten's mapping, and where the store keeps the entity under another member than its
identity names, or under none, it throws InvalidOperationException naming the entity, that member and the mapping the
store needs. An identity that computes its id names no member and passes. This amends
[ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md).

## Why

A warp that reads Postgres took an `IDocumentStore`, and added stores came with the constructor that takes one, so a
composer who wanted either built a Marten store and restated every identity in its mapping. A missing mapping met
the composer at the first read or write as Marten's `InvalidDocumentException`, which names Marten's convention of an
`Id` member, and a mapping naming another member saved under one id and looked up under another.

## How it works

`MemberNotingWarps` stands around the warps the function makes. Ahead of each answer it asks the warp's `Bypasses`
with scopes that cover no entity and note, for every entity asked for, the id member and the index members the
blueprints name. Marten maps an entity once, on its first use, so an entity a warp reads before any store opened it
takes its members all the same. A warp asks in its `Bypasses` for every entity it reads past its recall
([ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md)); an entity it leaves out there keeps Marten's
convention. Amended by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md): the noting scopes are handed to the
warp, which asks them for every entity it reads ahead of its statement.

The added stores stand inside the noting of id members and indexes, so their entities are laid out from the
blueprints as well, and `PostgresCommit` writes them in the transaction of the commit as on the document-store path.

`IdMemberVerifyingIdentities` reads `store.Options.FindOrResolveDocumentType(entity).IdMember`, and
`RememberingIdentities` around it asks once per entity.

## Measured

Release, macOS, Postgres 16 in Docker; a memory over a document store mapping `Post` to `PostId`; 400 commits of one
post each and 800 reads of one post by id, the median after 50, in milliseconds, three memories each:

| | commit | read |
|---|---:|---:|
| without the check | 0,67–0,71 | 0,27–0,28 |
| with the check | 0,62–0,70 | 0,25–0,28 |

The check lies within the spread of the runs.

## Consequences

- `PostgresMemory` gains `(connection, schema, Func<IDocumentStore, IWarps>, blueprints)` and
  `(connection, schema, Func<IDocumentStore, IWarps>, IChangeStagingStores<IDocumentSession>, blueprints)`; the
  constructors that take an `IWarps` chain to them.
- The constructors that take a document store keep their signatures and throw InvalidOperationException where the
  store's id member disagrees with an identity, at the first save or read of that entity.
- Indexes on a store of one's own stay with that store.
