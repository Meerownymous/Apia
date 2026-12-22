---
status: accepted
---

# A file commit appends what it changed

Amended by [ADR-0023](0023-a-file-commit-is-one-frame-of-the-directorys-log.md): a commit appends a frame to a log.
Amended by [ADR-0026](0026-a-commit-removes-and-erases-many-entities-together.md): adjoining entities share one erasing write.

Amended by [ADR-0076](0076-an-entity-is-stored-under-its-full-name.md): files carry the full name of the entity,
and the index ends in `.ids`.

Amended by [ADR-0077](0077-a-path-is-escaped-in-the-lines-of-a-publication.md): a path is escaped in its lines.

## Decision

On the file backend a commit appends the entities it changed. It writes a new index beside the current one. The
publication moves it into place with the files of every other entity ([ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md), [ADR-0012](0012-a-read-waits-for-a-publication.md)).

`All()` streams one fixed state while commits go ahead.

Replaced and deleted bytes wait for the readers of their state. Then a commit overwrites them with spaces.

A commit compacts once the bodies have more than twice the bytes of the live entities.

This amends [ADR-0013](0013-a-point-read-costs-the-index-and-the-entity.md): the index gets a file of its own.

## Why

A commit that rewrote the whole file took 413–434 ms for one entity among 200 000.

## Consequences

- A commit parses only the entities it changed. It still copies the index.

## Rejected

- A file per entity: `All()` took 4974 ms over 50 000 entities.
- Compaction on every replacing or deleting commit: two to two and a half times the cost of an erasure.
- An index in two levels: the index copy costs less than the commit's fixed 13 ms at 50 000 entities.
  ADR-0023 takes it.

## Format

- `<Entity>.index`: a head line, then one fixed-width line of 97 bytes per entity, sorted by id: id, version,
  offset, length. The head has four numbers of 19 digits each: entity count, bytes of the bodies, generation of
  this state, generation of its bodies.
- `<Entity>.<generation>.bodies`: the entities, one JSON object per line. A body has up to 2 147 483 647 bytes.
- `<Entity>.<generation>.reading`: the mark a reader of that state holds open. A stream left open keeps the bytes
  of its state on the disk.
- `.apia.deferred`: the erasures and deletions that wait for readers. Every later commit settles the list.
- A publication writes a record of its moves, flushes it and moves it into place. A run that finds a record
  finishes its moves first.
- A commit walks the index in blocks of 4096 lines.
- Under the read turn `All()` opens the index, the bodies and its mark. Then it reads block by block.
- `IndexedEntityFiles` refuses a directory in an earlier format: `<Entity>.entities` or `<Entity>.json` beside no
  `<Entity>.index`.
- A compaction copies the live bodies, byte for byte, into bodies of a new generation.
- A failed commit leaves appended bodies that no index names, until a compaction.
- A copy-on-write file system or an SSD may keep overwritten blocks until it reuses them.

## Measured

Three alternating runs each, milliseconds. Posts of about 240 bytes, before and after:

| Entities | One-entity commit | Seeding them in one commit | 200 point reads | `All()` |
| --- | --- | --- | --- | --- |
| 5 000, before | 25–26 | 42–46 | 16–22 | 9–12 |
| 5 000, after | 13–14 | 58–63 | 30–38 | 9–12 |
| 50 000, before | 135–146 | 99–134 | 11–17 | 47–57 |
| 50 000, after | 21–25 | 163–192 | 18–30 | 72–100 |
| 200 000, before | 413–434 | 317–360 | 9–13 | 220–240 |
| 200 000, after | 53–54 | 646–718 | 17–22 | 270–280 |

Compaction, rewriting 500 of 50 000 posts per commit, 250 commits, two runs:

| Copy | Median commit | Slowest commit, a compaction |
| --- | --- | --- |
| One read per kept entity | 33–40 | 683–872 |
| Runs of adjoining entities, up to a mebibyte | 28 | 58–136 |

Erasure, posts of about 280 characters, median per commit:

| Commit | No erasure | Erasure | Compaction on every such commit |
| --- | --- | --- | --- |
| Updating one of 1 000 | 8–12 | 16 | 13–14 |
| Updating one of 50 000 | 22 | 27–28 | 46–49 |
| Updating one of 200 000 | 55–56 | 61–63 | 135–146 |
| Deleting one of 200 000 | 53–58 | 61–65 | 136–139 |
| Updating 500 of 50 000 | 22–24 | 39–40 | 42–44 |

Eight commits at once: 44–46 commits a second without erasure, 35–37 with it, 22–24 with compaction. None was
stale. The flush of an erasure takes about 6 ms.

Index walk, one-entity commit with erasure:

| Entities | One array | Blocks of 256 lines | Blocks of 4096 lines | Blocks of 65 536 lines |
| --- | --- | --- | --- | --- |
| 5 000 | 18–20 | 17 | 16–17 | 16–17 |
| 50 000 | 28–29 | 18–20 | 18–21 | 19–20 |
| 200 000 | 63–66 | 30–32 | 28–33 | 30–33 |

`All()` over 200 000 posts of about 280 characters, each measurement in a process of its own:

| | Dictionary first | Streaming |
| --- | --- | --- |
| Memory `All()` holds halfway through | 145–149 MB | 10 MB |
| `All()` over every post | 252–259 ms | 210–235 ms |
| One-entity commit while an `All()` is open, median | 30–32 ms | 31–32 ms |
| One-entity commit, 5 000 / 50 000 / 200 000 posts | 17 / 18–19 / 28–31 ms | 16–17 / 19–20 / 27–32 ms |

Settling the waiting steps, 400 one-entity commits on 1 000 users:

| | Inside the moves | After the moves |
| --- | --- | --- |
| Median commit, first 50, an `All()` open throughout | 18–19 | 12–13 |
| Median commit, last 50, an `All()` open throughout | 33–34 | 14–15 |
| All 400 commits, an `All()` open throughout | 10 247–10 499 | 4 858–5 028 |
| All 400 commits, no `All()` open | 6 383–7 059 | 6 376–6 722 |
| `All()` over 50 000 posts | 73–76 | 54–62 |

Further costs:

- A commit that writes all entities of a kind costs about twice as much as before: it sorts and merges.
- A commit and `All()` hold one index block in memory, about 400 KB. `All()` also holds up to a mebibyte of bodies.
- A point read opens two files and costs about 0,05 ms more. `All()` costs up to 1,6 times as much.
- An erasure costs one write per entity and one flush per kind of entity. The next commit waits for it.
