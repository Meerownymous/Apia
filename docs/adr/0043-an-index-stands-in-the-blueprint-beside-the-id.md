---
status: accepted
---

# An index is in the blueprint, next to the id

## Decision

The blueprint of an entity names the members by which a memory finds it, next to its id:

```csharp
new EntityBlueprint<Follow>(
    follow => follow.FollowId,
    new EntityIndexes<Follow>(
        follow => follow.FollowedId,
        follow => new { follow.FollowerId, follow.FollowedId }
    )
)
```

A backend gets the id and each index as an expression. Postgres makes the member of the id Marten's document id.

Each argument of `EntityIndexes<T>` is one index: one member, or several as an anonymous object in column order. On Ram
and File, an index is used for conditions on its first member: an `==`, or a `Contains` over an array or a list. On
Postgres, it is on a column ([ADR-0064](0064-an-indexed-member-has-a-column-on-postgres.md)).

## Why

The member you search an entity by is a fact of the entity, just like its id.

## Consequences

- An index only changes speed: every backend gives the same answers.
- An identity written as a class gives its expression with `Statement()`.

## Rejected

- Passing the indexes to the Postgres constructor: you'd write every indexed member twice.
- An index as an `IFeature`: one of another entity would compile.
- A unique index: Postgres refuses a duplicate, but Ram and File keep it.
- Postgres indexes a member at its first `Matching`: a read would change the schema.
- A warning when a read has no index: every read would pay for the check.
- Postgres stores the id next to each document: a condition on the id would scan the table.
- Setting the member on the mapping afterwards: an unrelated table would fail Marten's validation.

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

### The id as an expression

Against 5c1c210: Release, Postgres 16 in Docker on macOS, 5 000 and 50 000 posts, median of five runs.

| At 50 000 posts | Before | After | Id next to the document |
| --- | --- | --- | --- |
| `post.PostId == id` | 0,29 ms | 0,30 ms | 12,4 ms |
| `ids.Contains(post.PostId)`, 50 ids | 0,44 ms | 0,43 ms | 13,6 ms |

- On Postgres, every figure stays within 7 %.
- Ram saves 50 000 posts in one commit in 21 ms (before: 32).
- Ram read-then-save commits, 64 at once: 179 000 a second (before: 197 000), runs from 166 000 to 241 000.
- On File, the difference is within the spread of its runs.
