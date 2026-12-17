---
status: accepted
---

# An index stands in the blueprint beside the id

Amended by [ADR-0064](0064-an-indexed-member-has-a-column-on-postgres.md): on Postgres an indexed member has a column.

## Decision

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

Each argument of `EntityIndexes<T>` is one index: a member, or several as an anonymous object in column order. Every
backend uses the indexes. On Ram and File an index serves an `==` or a `Contains` over an array or a list on its first
member.

## Why

Every read of the social network example beyond a read by id narrows by one member. A Postgres memory of a connection
string had no way to index it. The member an entity is asked by is a fact of the entity, as its id is.

## Consequences

- An index changes speed alone: every backend answers the same.
- An identity written as a class is a member identity (#96). `IIdentity<T>` answers its `Statement()`.

## Rejected

- `MemberIndexingPolicy<T>` handed to the Postgres constructor: every indexed member stands twice.
- An index as an `IFeature`: an index of one entity in the blueprint of another compiles.
- A unique index: Postgres refuses a duplicate where Ram and File keep it.
- Postgres indexing a member at its first `Matching`: a read changes the schema.
- A warning at a read without an index: a check on every read, for advice.

## Measured

Release, macOS, Postgres 16 in Docker. 100 000 posts of 10 000 authors. `Matching` with `post.AuthorId == author` and
with `authors.Contains(post.AuthorId)` over 50 authors, about 500 posts. Median of 15 reads, milliseconds.

| Backend  | `==` scan | `==` index | `Contains` scan | `Contains` index | one commit of all, scan | one commit of all, index |
|----------|----------:|-----------:|----------------:|-----------------:|------------------------:|-------------------------:|
| Ram      |      2,54 |       0,01 |            5,89 |             0,26 |                      52 |                       79 |
| File     |     39,14 |       0,30 |           40,52 |             2,51 |                     334 |                      276 |
| Postgres |     11,64 |       0,35 |           18,87 |             1,80 |                   1 359 |                    1 019 |

- Ram pays 27 ms for keeping the ids of 100 000 saves.
- File's `Contains` with every entity read one by one: 8,83 ms.
- Ram compiling the condition over the entities found: 1,35 ms for `==`, 1,57 ms for `Contains`.
- File's first read of a member after its log went into the index of ids reads every entity.
