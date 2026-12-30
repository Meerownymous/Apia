---
status: accepted
---

# A soft deleted entity is absent until a save restores it

## Decision

A read by id, the versions and the check of a commit leave out the same documents as Marten's own queries.

| Document | A read or a commit sees |
| --- | --- |
| soft deleted | nothing |
| of a sibling subclass | nothing |
| of a subclass, read through the base type | an entity of its stored class |

- If you save under the id of a soft deleted document, the document is restored. The upsert of
  [ADR-0079](0079-a-postgres-save-is-a-statement-of-apia.md) removes the mark of the deletion.
- If Marten's own function saves, one more statement per entity restores the document.
- A stale commit names the class that the branch read. Before, it named the root of the hierarchy.

This amends [ADR-0026](0026-a-commit-removes-and-erases-many-entities-together.md): reads, checks and restorations now
write the filters themselves.

## Why

If somebody has deleted a document, a branch could still build on it.

## Consequences

- `MartenFilterClauses` contains the filters for deletions and subclasses, for each read and check.
- In a store with foreign keys, Marten sorts a batch and puts deletions first. So a commit checks its reads before the
  batch, with one round trip for each entity.
- A save under the id of a sibling subclass still replaces that document.
- With `PartitionOn`, a save restores every deleted row of an id.

## Rejected

- A second statement for every restoration: 18 % fewer saves with eight writers.
- Marten's `UndoDeleteWhere`: Marten expects a result from it that never comes, and reads the next one in its place.
- A read through `session.Query<T>()`: it returns no version.
