---
status: accepted
---

# A commit removes and erases many entities together

Amended by [ADR-0078](0078-a-soft-deleted-entity-is-absent.md): if a soft deleted entity is saved, it is restored.

## Decision

If a commit removes 16 or more entities of one kind, `PostgresStore` queues one delete that names every id, as Marten's
`DeleteWhere`. For a subclass in a document hierarchy, it does so from the first removal.

On File, entities that are removed together share one erasure if their bytes are next to each other, up to a mebibyte.

## Why

With one queued delete per id, the time grows quadratically. On File, each entity was erased separately, with a seek and
a write.

## Consequences

- Tenants, soft deletes and foreign keys work as they do for a delete by id.
- If you remove a subclass under the id of a sibling subclass, that document stays, as on Ram and File.
- A Marten session listener sees one deletion with a condition.
- If the entities before and after a deleted one stay, it is still erased separately.
- This extends [ADR-0021](0021-a-postgres-store-streams-and-saves-many-entities-at-once.md) and amends
  [ADR-0019](0019-a-file-commit-appends-what-it-changed.md).

## Rejected

- `delete … where id = any(?)` as raw SQL: the statement would have to handle tenancy, soft delete and hierarchies
  itself.
- One delete for all from the first removal on: a commit with one removal runs 9 % slower.
- Chunks of a thousand: 46 ms against 28 ms for 50 000 ids.
- Compact on every commit that deletes: it costs two to two and a half times as much.

## Measured

One commit that deletes everything: half posts of 280 characters, half tags. Median of three, Release, Postgres 16 in
Docker on macOS. Before is `main` at a6ab74a.

| Deletions | 1 000 | 12 500 | 50 000 | 100 000 |
| --- | --- | --- | --- | --- |
| Postgres before / after | 80 / 51 ms | 475 / 76 ms | 3 469 / 84 ms | 12 975 / 140 ms |
| File before / after | 38 / 31 ms | 123 / 46 ms | 324 / 151 ms | 551 / 163 ms |
| Ram, unchanged | 0 ms | 1 ms | 3 ms | 6 ms |

Commits a second, if each deletes this many documents of one entity:

| Deletions in a commit | 1 | 4 | 16 | 64 |
| --- | --- | --- | --- | --- |
| One delete per id | 1 843 | 1 781 | 1 530 | 856 |
| One delete for all ids | 1 685 | 1 657 | 1 658 | 1 438 |

- Queued `session.Delete<T>(id)`: 253 / 729 / 2 921 / 11 961 ms for 12 500 / 25 000 / 50 000 / 100 000 ids.
- Every second entity of 100 001 deleted: File takes about 300 ms. Before, it took 370.
- Readers wait 8–20 ms for the record of that publication. Before, they waited 17–33 ms.
