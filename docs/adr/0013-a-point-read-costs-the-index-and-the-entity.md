---
status: accepted
---

# A point read costs the index and the entity

Amended by [ADR-0019](0019-a-file-commit-appends-what-it-changed.md): the index and the bodies each get a file, and a commit appends.

Amended by [ADR-0076](0076-an-entity-is-stored-under-its-full-name.md): a directory with files under the short
name of an entity is refused.

## Decision

On the file backend a point read costs the index of its entity and the bytes of that one entity. A read searches
the index and reads one entity. `Versions` answers from the index alone. Each read starts afresh from the file,
which keeps the shared read turn of [ADR-0012](0012-a-read-waits-for-a-publication.md).

## Why

One JSON document for all entities of a kind was parsed for every point read. 200 point reads took 9764 ms.

## Consequences

- A commit that compares 50 ids takes 198 ms, from 2770 ms.
- `All()` and full writes cost slightly more and stay linear.
- `IndexedEntityFiles` refuses a directory an earlier version wrote: `<Entity>.json` beside no `<Entity>.entities`.
- `PointReadTests` holds a point read to one parse.

## Rejected

- One JSON document: 9764 ms for 200 point reads.
- That document parsed and held: 3714 ms for 50 reads beside 50 commits.
- A file per entity: `All()` takes 4974 ms.
- 256 files, chosen by id hash: 62 ms for 200 point reads, against 8 ms.

## Format

One file per kind of entity, `<Entity>.entities`:

- a first line of ten digits: the entity count;
- one fixed-width line per entity, sorted by id: id, version, offset, length;
- the entities, one JSON object per line, in index order.

## Measured

50 000 posts, milliseconds:

| Shape | 200 point reads | 50 reads beside 50 commits | `All()` |
| --- | --- | --- | --- |
| One JSON document | 9764 | 6129 | 59 |
| That document parsed and held | 3 | 3714 | 59 |
| A file per entity | 39 | 253 | 4974 |
| 256 files, chosen by id hash | 62 | 254 | 69 |
| One file, index at its head | 8 | 3017 | 78 |

200 point reads through the index alone: 8 ms at 50 000 entities, 6 ms at 500 000.
