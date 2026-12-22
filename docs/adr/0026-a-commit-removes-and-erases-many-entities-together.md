---
status: accepted
---

# A commit removes and erases many entities together

Amended by [ADR-0078](0078-a-soft-deleted-entity-is-absent.md): a save restores a soft deleted entity.

## Decision

From 16 removals of one entity on, `PostgresStore` queues one delete that names every id, as Marten's `DeleteWhere`.
A subclass of a document hierarchy takes that delete from the first removal.

On File, entities removed together whose bytes adjoin share one erasure, up to a mebibyte.

## Why

One queued delete for each id grows quadratically. On File each entity had an erasure of its own, with a seek and a
write.

## Consequences

- A tenant, a soft delete and a foreign key hold as for a delete by id.
- A removal of a subclass under the id of a sibling subclass leaves that document, as Ram and File do.
- A Marten session listener sees one deletion with a condition.
- An entity deleted from between others that stay keeps an erasure of its own.
- Extends [ADR-0021](0021-a-postgres-store-streams-and-saves-many-entities-at-once.md) and amends
  [ADR-0019](0019-a-file-commit-appends-what-it-changed.md).

## Rejected

- `delete … where id = any(?)` as raw SQL: the statement spells tenancy, soft delete and hierarchies itself.
- The one delete from the first removal: a commit of one removal runs 9 % slower.
- Chunks of a thousand: 46 ms against 28 ms for 50 000 ids.
- Compacting on every commit that deletes: two to two and a half times the cost.

## Measured

One commit, half posts of 280 characters and half tags, all deleted. Median of three, Release, Postgres 16 in Docker on
macOS, before at `main` a6ab74a.

| Deletions | 1 000 | 12 500 | 50 000 | 100 000 |
| --- | --- | --- | --- | --- |
| Postgres before / after | 80 / 51 ms | 475 / 76 ms | 3 469 / 84 ms | 12 975 / 140 ms |
| File before / after | 38 / 31 ms | 123 / 46 ms | 324 / 151 ms | 551 / 163 ms |
| Ram, unchanged | 0 ms | 1 ms | 3 ms | 6 ms |

Commits a second, each deleting this many documents of one entity:

| Deletions in a commit | 1 | 4 | 16 | 64 |
| --- | --- | --- | --- | --- |
| One delete per id | 1 843 | 1 781 | 1 530 | 856 |
| One delete naming all | 1 685 | 1 657 | 1 658 | 1 438 |

- Queued `session.Delete<T>(id)`: 253 / 729 / 2 921 / 11 961 ms for 12 500 / 25 000 / 50 000 / 100 000 ids.
- Every second entity of 100 001 deleted: File takes about 300 ms, 370 before.
- Readers wait 8–20 ms for that publication's record, 17–33 ms before.
