---
status: accepted
---

# An indexed member gets its own column on Postgres

## Decision

A Postgres memory composed from a connection string keeps each indexed member in a column next to the document. The
index is on that column:

```csharp
new EntityBlueprint<Post>(
    post => post.PostId,
    new EntityIndexes<Post>(post => post.AuthorId)
)
```

- The column of `AuthorId` is `member_author_id`. The prefix avoids clashes with reserved words and with Marten's
  columns.
- A `Guid`, a `string`, an `int`, a `long`, a `bool`, a `decimal` and a `DateOnly` get a column (`IsKeptInColumn`).
- Every other member is indexed inside the document, as before. Postgres stores a time less precisely than .NET.
- A bulk commit fills the columns from the documents, in the same statement.

This amends [ADR-0043](0043-an-index-stands-in-the-blueprint-beside-the-id.md).

## Why

Postgres can only count from an index alone if the index is on a column. With an index inside the document, it opens
every row it finds. At five million posts, a warp that counted the 5 000 posts of an author answered 34 times a second.

## Consequences

- A warp in SQL may read the column: `where member_author_id = @author`.
- The first start on an existing table adds the columns and fills them. The table is blocked meanwhile.
- Marten replaces the functions that save. A process with an older version then fails to save, so stop it first.

## Rejected

- Naming the column in the application's own Marten store: the index would be defined in two places.
- Adding a column to the table by hand: Marten drops a column that is missing from its mapping.
- A column for every member: each save would pay for members that no query asks for.

## Measured

Release, macOS, Postgres 16 in Docker, posts of 1 000 authors, median of three to five rounds of 2 s. Operations a
second, with eight workers at once:

| Postgres | Before | After |
| --- | --- | --- |
| The posts of an author counted by a warp, 50 000 posts | 12 689 | 13 528 |
| The same, 5 million posts | 34 | 7 465 |
| Commits of one new post, 50 000 posts | 6 614 | 6 315 |
| Read a post, change it, commit, 50 000 posts | 4 556 | 4 374 |

- One commit of 50 000 posts takes 495 ms, compared to 465 ms before. The rounds of both overlap.
- A table of 5 million posts grows from 2 136 MB to 2 238 MB.
- The first start on a table of 5 million posts answered after 41 s, the second after 0,2 s.
