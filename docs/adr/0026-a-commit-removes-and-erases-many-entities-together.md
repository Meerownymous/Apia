---
status: accepted
---

# A commit removes and erases many entities together

From 16 removals of one type on, `PostgresStore` queues one delete naming every id, as Marten's own
`DeleteWhere` over `id = any(?)`; a subclass of a document hierarchy takes that delete from the first removal.
On File, entities ended together whose bytes adjoin carry one erasure over the run, up to a mebibyte, and a
publication reads only the moves of its record while readers wait.

Extends [ADR-0021](0021-a-postgres-store-streams-and-saves-many-entities-at-once.md) to removals and amends
the cost [ADR-0019](0019-a-file-commit-appends-what-it-changed.md) gives an erasure.

## Why

Queueing `session.Delete<T>(id)` grows quadratically: 253 / 729 / 2 921 / 11 961 ms for 12 500 / 25 000 /
50 000 / 100 000 ids. On File, 100 001 deletions took about 120 ms before the bytes of a deleted entity were
erased and about 570 ms after: each entity had an erasure of its own, recorded as a line, parsed twice and
carried out by a seek and a write, while its bytes lay beside those of the next.

One commit, half posts of 280 characters and half tags, all deleted, median of three, Release, Postgres 16 in
Docker on macOS, before at `main` a6ab74a:

| Deletions | 1 000 | 12 500 | 50 000 | 100 000 |
| --- | --- | --- | --- | --- |
| Postgres before / after | 80 / 51 ms | 475 / 76 ms | 3 469 / 84 ms | 12 975 / 140 ms |
| File before / after | 38 / 31 ms | 123 / 46 ms | 324 / 151 ms | 551 / 163 ms |
| Ram, unchanged | 0 ms | 1 ms | 3 ms | 6 ms |

Every second entity of 100 001 deleted, which leaves runs of about two: File takes about 300 ms against 370
before. Readers wait 8–20 ms for that publication's record where they waited 17–33 ms.

Commits a second, each deleting this many documents of one type:

| Deletions in a commit | 1 | 4 | 16 | 64 |
| --- | --- | --- | --- | --- |
| One delete per id | 1 843 | 1 781 | 1 530 | 856 |
| One delete naming all | 1 685 | 1 657 | 1 658 | 1 438 |

One statement for 50 000 ids takes 28 ms; chunks of a thousand take 46 ms.

Eight branches deleting distinct documents at once all commit, before and after, over five rounds of 800 to
100 000 stored documents and 20 to 1 000 removals each. Their wall time stays or falls: 204 to 69 ms where
each branch read its 1 000 documents first.

## Consequences

- A tenant, a soft delete and a foreign key between types hold for the one delete as for a delete by id. A
  soft-deleted document keeps the time of its first deletion when the one delete names it again.
- A removal of a subclass that names the id of a sibling subclass leaves that document, as Ram and File do.
  Marten's delete by id removes it.
- A Marten session listener sees one deletion with a condition where a commit removes 16 or more of a type.
- A run's erasure overwrites the newlines between its entities with spaces; no index names them.
- Entities saved through the log, or deleted from between others that stay, keep an erasure each. The cost of
  a File deletion grows with the entities it ends: the index finds each one's bytes, and the record names each
  run before they are overwritten.
- `PostgresStoreTests` holds that a commit of a thousand removals sends one delete and that a removal keeps a
  sibling subclass's document; `IndexedEntityFilesTests` holds that adjoining entities removed together are one
  erasure. The three fail against a6ab74a.

## Considered Options

- `delete … where id = any(?)` through `QueueSqlCommand` — the statement would have to spell tenancy, soft
  delete and hierarchies itself.
- The one delete from the first removal — a commit of one removal, the common one, runs 9 % slower.
- Deletes in chunks of a thousand, as the saves are — 46 ms against 28 ms for 50 000 ids.
- Compacting a type on every commit that deletes — ADR-0019 measured it at two to two and a half times the cost.
