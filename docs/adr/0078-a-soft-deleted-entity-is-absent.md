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

- A save under a soft deleted id restores the document. The upsert of
  [ADR-0079](0079-a-postgres-save-is-a-statement-of-apia.md) takes the mark of the deletion away.
- Where Marten's own function saves, one more statement per entity restores.
- A stale commit names the class the branch read, where it named the root of the hierarchy.

This amends [ADR-0026](0026-a-commit-removes-and-erases-many-entities-together.md): a read, a check and a
restoration spell the filters themselves.

## Why

We do not want a branch to build on a document that someone has deleted.

## Consequences

- `MartenFilterClauses` holds the filters of deletions and subclasses for each read and check.
- In a store with foreign keys, Marten sorts a batch, deletions first. So a commit checks its reads ahead of it, one round
  trip for each entity.
- A save under the id of a sibling subclass still replaces that document.
- With `PartitionOn`, a save restores each deleted row of an id.

## Rejected

- A second statement for every restoration: 18 % fewer saves at eight writers.
- Marten's `UndoDeleteWhere`: Marten expects a result of it that never comes, and reads the next one in its place.
- A read through `session.Query<T>()`: it gives no version.
