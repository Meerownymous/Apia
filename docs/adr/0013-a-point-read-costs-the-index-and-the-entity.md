---
status: accepted
---

# A point read costs the index and the entity

On the file backend a point read costs the type's index and the one entity's bytes. A type's file,
`<Type>.entities`, holds:

- a first line of ten digits: the entity count;
- one fixed-width line per entity, sorted by id: id, version, offset, length;
- the entities, one JSON object per line, in index order.

A read searches the index and reads one entity; `Versions` answers from the index alone. Each read
starts afresh from the file, which keeps ADR-0012's shared read turn.

## What was measured

50 000 posts, milliseconds:

| Shape | 200 point reads | 50 reads beside 50 commits | `All()` |
| --- | --- | --- | --- |
| One JSON document per type | 9764 | 6129 | 59 |
| That document parsed and held | 3 | 3714 | 59 |
| A file per entity | 39 | 253 | 4974 |
| 256 files, chosen by id hash | 62 | 254 | 69 |
| One file, index at its head | 8 | 3017 | 78 |

The index alone stays flat as the type grows: 8 ms at 50 000 entities, 6 ms at 500 000.

## Consequences

- A commit comparing 50 ids takes 198 ms, from 2770 ms.
- `All()` and full writes cost slightly more and stay linear.
- `IndexedEntityFiles` refuses a directory an earlier version wrote, `<Type>.json` beside no
  `<Type>.entities`.
- `PointReadTests` holds a point read to one parse.
- [ADR-0019](0019-a-file-commit-appends-what-it-changed.md) moves the index into `<Type>.index` and the
  entities into `<Type>.<generation>.bodies`, where a commit appends what it changed.
