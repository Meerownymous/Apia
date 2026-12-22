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

- A save under a soft deleted id restores the document. `RestoringUpsertOperation` writes the row and takes the mark
  of the deletion away in one statement, in place of Marten's upsert function.
- Where `IsRestoredByUpsert` does not hold, Marten's function saves, and one more statement per entity restores.
- A stale commit names the class the branch read, where it named the root of the hierarchy.

This amends [ADR-0026](0026-a-commit-removes-and-erases-many-entities-together.md): a read, a check and a
restoration spell the filters themselves.

## Why

We do not want a branch to build on a document that someone has deleted.

## Consequences

- `MartenFilterClauses` holds the filters of deletions and subclasses for each read and check.
- We now name the columns that Marten fills. A new Marten may add one: the tests named `AsMartenWrites` compare rows.
- In a store with foreign keys, Marten sorts a batch, deletions first. So a commit checks its reads ahead of it, one round
  trip for each entity.
- A save under the id of a sibling subclass still replaces that document.
- With `PartitionOn`, a save restores each deleted row of an id.

## Rejected

- Marten's `UndoDeleteWhere`: Marten expects a result of it that never comes, and reads the next one in its place.
- A second statement for every restoration: 18 % fewer saves at eight writers.
- A read through `session.Query<T>()`: it gives no version.

## Measured

Commits a second on Postgres 16, Release, pool of 12, 10 000 posts, median of three runs of 1.2 seconds.

| Commit of a soft deleted entity | Writers | Before | After |
| --- | --- | --- | --- |
| Save one new | 1 | 3 033 | 2 984 |
| | 8 | 4 701 | 10 299 |
| | 64 | 4 414 | 11 067 |
| Read, save one | 1 | 1 655 | 1 591 |
| | 8 | 3 945 | 4 120 |
| Save 1 000 | 1 | 85 | 141 |

- Marten's function reads each row back, for which Postgres refuses commits beside it. The statement reads nothing.
- An entity that Marten deletes for good stays within the spread.
