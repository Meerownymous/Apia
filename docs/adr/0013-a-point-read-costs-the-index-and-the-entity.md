---
status: accepted
---

# A point read only reads the index and one entity

Amended by [ADR-0019](0019-a-file-commit-appends-what-it-changed.md): the index and the bodies each get a file, and a commit appends.

Amended by [ADR-0076](0076-an-entity-is-stored-under-its-full-name.md): a directory is refused if its files carry the
short name of an entity.

## Decision

On the file backend, a point read searches the index of its entity and reads the bytes of that one entity. `Versions`
only needs the index. Each read opens the file anew, so the shared read turn of
[ADR-0012](0012-a-read-waits-for-a-publication.md) stays.

## Why

All entities of a kind were in one JSON document, and every point read parsed all of it. 200 point reads took 9764 ms.

## Consequences

- A commit that compares 50 ids takes 198 ms. Before, it took 2770 ms.
- `All()` and full writes cost slightly more and stay linear.
- `IndexedEntityFiles` refuses a directory that an earlier version wrote: it has `<Entity>.json` but no
  `<Entity>.entities`.
- `PointReadTests` checks that a point read only parses once.

## Rejected

- One JSON document: 9764 ms for 200 point reads.
- That document, parsed once and kept in memory: 3714 ms for 50 reads during 50 commits.
- A file per entity: `All()` takes 4974 ms.
- 256 files, chosen by a hash of the id: 62 ms for 200 point reads, against 8 ms.

## Format

One file per kind of entity, `<Entity>.entities`:

- a first line of ten digits: the entity count;
- one fixed-width line per entity, sorted by id: id, version, offset, length;
- the entities, one JSON object per line, in index order.

## Measured

50 000 posts, milliseconds:

| Shape | 200 point reads | 50 reads during 50 commits | `All()` |
| --- | --- | --- | --- |
| One JSON document | 9764 | 6129 | 59 |
| That document, kept in memory | 3 | 3714 | 59 |
| A file per entity | 39 | 253 | 4974 |
| 256 files, chosen by a hash of the id | 62 | 254 | 69 |
| One file that starts with the index | 8 | 3017 | 78 |

200 point reads that only need the index: 8 ms at 50 000 entities, 6 ms at 500 000.
