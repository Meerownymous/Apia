---
status: accepted
---

# An indexed member has a column of its own on Postgres

## Decision

A Postgres memory of a connection string keeps each member that the blueprint indexes in a column beside the document.
The index stands on the column:

```csharp
new EntityBlueprint<Post>(
    post => post.PostId,
    new EntityIndexes<Post>(post => post.AuthorId)
)
```

- The column of `AuthorId` is `member_author_id`. The prefix keeps it clear of reserved words and of Marten's columns.
- A `Guid`, a `string`, an `int`, a `long`, a `bool`, a `decimal` and a `DateOnly` get a column (`IsKeptInColumn`).
- Every other member is indexed inside the document, as before. Postgres rounds a time that .NET counts further.
- A commit in bulk fills the columns from the documents, in the same statement.

This amends [ADR-0043](0043-an-index-stands-in-the-blueprint-beside-the-id.md).

## Why

Postgres counts by an index alone where the index stands on a column. An index inside the document makes it open every
row it finds. At five million posts, a warp that counted the 5 000 posts of an author answered 34 times a second.

## Consequences

- A warp in SQL may read the column: `where member_author_id = @author`.
- The first start on an existing table adds the columns and fills them. The table waits meanwhile.
- Marten replaces the functions that save. A process of an older version fails to save from then on, so stop it ahead.

## Rejected

- The column named in the application's own Marten store: the index would stand in two places.
- A column added to the table by hand: Marten drops a column that its mapping leaves out.
- A column for every member: a save would pay for members that nothing asks by.

## Measured

Release, macOS, Postgres 16 in Docker, posts of 1 000 authors, median of three to five rounds of 2 s. A second, eight at
work at once:

| Postgres | Before | After |
| --- | --- | --- |
| The posts of an author counted by a warp, 50 000 posts | 12 689 | 13 528 |
| The same, 5 million posts | 34 | 7 465 |
| Commits of one new post, 50 000 posts | 6 614 | 6 315 |
| Read a post, change it, commit, 50 000 posts | 4 556 | 4 374 |

- One commit of 50 000 posts takes 495 ms, against 465 ms before. The rounds of both overlap.
- A table of 5 million posts grows from 2 136 MB to 2 238 MB.
- The first start on a table of 5 million posts answered after 41 s, the second after 0,2 s.
