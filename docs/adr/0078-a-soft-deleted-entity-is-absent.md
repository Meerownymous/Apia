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

- A save under a soft deleted id restores the document. One statement per entity, ahead of the saves, takes the mark
  of the deletion away.
- A stale commit names the class the branch read, where it named the root of the hierarchy.

## Why

We do not want a branch to build on a document that someone has deleted. We do not want `Entity(id)` and `All()` to
disagree about one id.

## Consequences

- `VisibilityClauses` holds the filters once, for each statement that Apia writes itself.
- A soft delete keeps the version of its row. The commit is `Stale` because the row is filtered out.
- An entity that Marten deletes for good, and one without subclasses, sends the same statements as before.
- A save under the id of a sibling subclass still replaces that document.

## Rejected

- Marten's `UndoDeleteWhere`: Marten expects a result of it that never comes, and reads the next one in its place.
- The restoration behind the saves: with deleted rows in a partition of their own, the save adds a second row there.
- A read through `session.Query<T>()`: it gives no version.
