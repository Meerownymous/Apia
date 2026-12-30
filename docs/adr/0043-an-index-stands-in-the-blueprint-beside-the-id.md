---
status: accepted
---

# An index is in the blueprint, next to the id

Amended by [ADR-0064](0064-an-indexed-member-has-a-column-on-postgres.md): on Postgres an indexed member has a column.

## Decision

The blueprint of an entity names the members by which a memory finds it, next to its id:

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

Each argument of `EntityIndexes<T>` is one index. It is one member, or several as an anonymous object in column order.
Every backend uses the indexes. On Ram and File, an index is used for conditions on its first member: an `==`, or a
`Contains` over an array or a list.

## Why

In the social network example, every read narrows by one member, unless it reads by id. If you composed a Postgres
memory from a connection string, you couldn't index that member. The member you search an entity by is a fact of the
entity, just like its id.

## Consequences

- An index only changes speed: every backend gives the same answers.
- An identity written as a class is a member identity (#96). `IIdentity<T>` gives its expression with `Statement()`.

## Rejected

- Passing `MemberIndexingPolicy<T>` to the Postgres constructor: you'd write every indexed member twice.
- An index as an `IFeature`: you could put an index of one entity into the blueprint of another, and it would compile.
- A unique index: Postgres refuses a duplicate, but Ram and File keep it.
- Postgres indexes a member at its first `Matching`: a read would change the schema.
- A warning when a read has no index: every read would pay for a check that only gives advice.

## Measured

Release, macOS, Postgres 16 in Docker. 100 000 posts of 10 000 authors. `Matching` with `post.AuthorId == author` and
with `authors.Contains(post.AuthorId)` over 50 authors, about 500 posts. Median of 15 reads, milliseconds.

| Backend  | `==` scan | `==` index | `Contains` scan | `Contains` index | one commit of all, scan | one commit of all, index |
|----------|----------:|-----------:|----------------:|-----------------:|------------------------:|-------------------------:|
| Ram      |      2,54 |       0,01 |            5,89 |             0,26 |                      52 |                       79 |
| File     |     39,14 |       0,30 |           40,52 |             2,51 |                     334 |                      276 |
| Postgres |     11,64 |       0,35 |           18,87 |             1,80 |                   1 359 |                    1 019 |

- Ram needs 27 ms to keep the ids of 100 000 saves.
- If File reads every entity one by one, `Contains` takes 8,83 ms.
- If Ram compiles the condition for the entities it found, `==` takes 1,35 ms and `Contains` 1,57 ms.
- After File's log was merged into the index of ids, the first read of a member reads every entity.
