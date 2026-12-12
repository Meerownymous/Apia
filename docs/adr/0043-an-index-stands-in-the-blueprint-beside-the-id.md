---
status: accepted
---

# An index stands in the blueprint beside the id

An entity's blueprint names the members a memory finds it by, beside its id:

```csharp
new EntityBlueprint<Follow>(
    new FollowIdentity(),
    new EntityIndexes<Follow>(
        follow => follow.FollowedId,
        follow => new { follow.FollowerId, follow.FollowedId }
    ),
    new BlobFeature(contents)
)
```

Each argument of `EntityIndexes<T>` is one index: a member, or several as an anonymous object, whose order is the order
of the columns. An index carries no uniqueness and takes a member of any kind. `IBlueprint` answers `Indexes()` beside
`Identities()`, and `ImprintedMemory` hands both to the backend, as the identities reach it today
([ADR-0031](0031-an-identity-reaches-a-backend-as-an-expression.md)). `IFeature` stays as it is.

A Postgres memory composed from a connection string lays each index out in Marten. Composed from a document store it
keeps that store's settings, as it does for the ids ([ADR-0027](0027-a-postgres-memory-is-composed-from-a-connection-string.md)).
Ram and File use the indexes, as the measurement below shows the scan costs on both.

`IndexedValues<T>` finds what a condition asks of the first member of an index: the value of an `==`, or the values
of a `Contains` over an array or a list, in a part joined by `&&`. A member whose values equal otherwise than by
`Equals`, a part under `||` or `!`, and a set, whose `Contains` may compare by a comparer of its own, ask nothing, and
the memory reads every entity. Ram keeps the ids of each such member by value and renews them with every commit. File
finds them once for each state of its index of ids, reads what its log holds of the entity entity by entity, and opens
each file of bodies once for the entities it finds there. Both read only the entities found and hold them to the whole
condition, interpreted, since compiling it cost more than reading them.

## Why

Every read path of the social network example beyond a read by id narrows by one member, and a Postgres memory of a
connection string offered no way to index it. The member an entity is asked by is a fact of the entity, as its id is,
and the blueprint already carries that fact to every backend. A Postgres argument of its own repeated every indexed
member beside the blueprint, the way every id was repeated before ADR-0027.

An index changes only how fast a memory answers, so every backend answers the same with it or without it
([ADR-0005](0005-every-backend-behaves-the-same.md)).

## Measured

Release, macOS, Postgres 16 in Docker; 100 000 posts of 10 000 authors, ten each; `Matching` with
`post.AuthorId == author` and with `authors.Contains(post.AuthorId)` over 50 authors, about 500 posts; the median of
15 reads after two discarded ones, in milliseconds.

| Backend  | `==` scan | `==` index | `Contains` scan | `Contains` index | one commit of all, scan | one commit of all, index |
|----------|----------:|-----------:|----------------:|-----------------:|------------------------:|-------------------------:|
| Ram      |      2,54 |       0,01 |            5,89 |             0,26 |                      52 |                       79 |
| File     |     39,14 |       0,30 |           40,52 |             2,51 |                     334 |                      276 |
| Postgres |     11,64 |       0,35 |           18,87 |             1,80 |                   1 359 |                    1 019 |

Ram reads compiled conditions over every entity, File reads every entity of its files; both scans grow with the
entities. With every entity read one by one, File's `Contains` took 8,83 ms; opening each file of bodies once brought
it to 2,51. Ram compiling the condition over the entities found took 1,35 ms for `==` and 1,57 for `Contains`. Ram pays
27 ms for keeping the ids of 100 000 saves; the commits of File and Postgres moved within the spread of their runs.
File's first read of a member after its log was taken into the index of ids reads every entity, as a scan does.

## Consequences

- "Index" names both the member indexes and the index of ids that File keeps; File's `IEntityIndex`,
  `SortedEntityIndex` and `EntityIndexEnvelope` are `IIdIndex`, `SortedIdIndex` and `IdIndexEnvelope`.
- `IdentityEnvelope<T>` takes an expression, so an identity written as a class is a member identity and a Postgres
  memory of a connection string keeps its entity (#96). `IIdentity<T>` answers its `Statement()`, the option
  [ADR-0031](0031-an-identity-reaches-a-backend-as-an-expression.md) set aside while every hand-written identity
  would change; they wear the envelope now, and an id computed by hand is an `AsIdentity<T>`.
- `PostgresMemory` loses the constructor that took Marten document policies, and `MemberIndexingPolicy<T>` goes.
  `PostgresContents` is composed from a connection string and a schema as well, so Timelines composes its Postgres
  memory from the connection string.
- A memory reports no missing index. `README.md` advises indexing every member a condition narrows by.

## Considered Options

- `MemberIndexingPolicy<T>`, a Marten `IDocumentPolicy` handed to the Postgres constructor — Marten reaches the
  signature, and every indexed member stands a second time beside the blueprint.
- An index as an `IFeature` — a feature serves any entity and is typed only when it is imprinted, so an index of one
  entity placed in the blueprint of another compiles.
- A unique index — Postgres refuses a duplicate where Ram and File keep it; uniqueness is a requirement of a use case.
- Postgres indexing a member at its first `Matching` — a read changes the schema.
- A warning at a read on a member without an index — a check on every read for what is advice.
