---
status: accepted
---

# A soft deleted entity is absent until a save restores it

## Decision

A read by id, the versions and the check of a commit leave out what Marten's own queries leave out.

| Document | A read or a commit sees |
| --- | --- |
| soft deleted | nothing |
| of a sibling subclass | nothing |
| of a subclass, read through the base type | an entity of its stored class |

- A save under a soft deleted id restores the document. One statement per entity, behind the saves, takes the mark
  of the deletion away. Where deleted rows have a partition of their own, it deletes the old row.
- A stale commit names the class the branch read, where it named the root of the hierarchy.

This amends [ADR-0026](0026-a-commit-removes-and-erases-many-entities-together.md): a read, a check and a
restoration spell the filters themselves.

## Why

We do not want a branch to build on a document that someone has deleted.

## Consequences

- `MartenFilterClauses` holds the filters of deletions and subclasses for each read and check.
- An entity that Marten deletes for good, and one without subclasses, sends the same statements as before.
- In a store with foreign keys, Marten sorts a batch, deletions first. So a commit checks its reads ahead of it: one round
  trip more for each entity it read.
- A save under the id of a sibling subclass still replaces that document.
- An id in two partitions of a member, as `PartitionOn` allows: a save restores each of its deleted rows.

## Rejected

- Marten's `UndoDeleteWhere`: Marten expects a result of it that never comes, and reads the next one in its place.
- The restoration ahead of the saves: Postgres refuses commits beside it that save entities of their own.
- A read through `session.Query<T>()`: it gives no version.

## Measured

Commits a second on Postgres 16, Release, pool of 12, 10 000 posts, median of three runs of 1.2 seconds.

| Commit of a soft deleted entity | Writers | Before | After |
| --- | --- | --- | --- |
| Save one new | 1 | 2 965 | 2 858 |
| | 8 | 4 502 | 3 706 |
| | 64 | 4 284 | 3 487 |
| Read, save one | 1 | 1 661 | 1 581 |
| | 8 | 3 714 | 3 513 |

- With the restoration ahead of the save: 3 368 at 8 writers, 3 101 at 64.
- An entity that Marten deletes for good stays within the spread.
