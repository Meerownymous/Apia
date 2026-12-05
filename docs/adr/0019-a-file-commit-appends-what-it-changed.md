---
status: accepted
---

# A file commit appends what it changed

On the file backend a commit appends the entities it changed, and the bodies of every other entity stay in
place until a compaction copies them. A type keeps two files:

- `<Type>.index`: a head line with the entity count and the bytes their bodies take, then one fixed-width
  line per entity, sorted by id: id, version, offset, length.
- `<Type>.bodies`: the entities, one JSON object per line.

A commit appends its saved entities to `<Type>.bodies`, behind every byte the current index names, and
writes the new index beside the current one. It walks the old index front to back a block of 4096 lines
at a time, merges its changes in, which it sorts by id, and writes each block of the new index as it goes;
the head with the count and the live bytes goes in last. The publication moves the index into place together with
every other type's files ([ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md),
[ADR-0012](0012-a-read-waits-for-a-publication.md)), so a commit across entity types stays all or nothing.
Until then a read follows the current index to the bytes it names. A commit that fails leaves bytes that
no index names.

Once the index is in place, the publication overwrites the bytes of every entity the commit replaced or
deleted with spaces. An earlier state and a deleted entity leave the files with the commit that ends them.
The publication records these erasures with its moves, so the next run finishes them after a failure
part-way. A record the system refuses to delete throws: replayed after a compaction, its erasures would hit
other entities' bytes.

A commit that finds the bodies holding more than twice the bytes of the live entities copies the live
bodies byte for byte into a new `<Type>.bodies`, in the same walk, and publishes it with the index. Stored bytes come through a
compaction unchanged, and the cost of a change stays constant on average.

This amends [ADR-0013](0013-a-point-read-costs-the-index-and-the-entity.md): its index moves into a file
of its own, and a point read still costs the index and the one entity.

## What was measured

Posts of about 240 bytes each, three alternating runs of the code before and after, milliseconds:

| Entities | One-entity commit | Seeding them in one commit | 200 point reads | `All()` |
| --- | --- | --- | --- | --- |
| 5 000, before | 25–26 | 42–46 | 16–22 | 9–12 |
| 5 000, after | 13–14 | 58–63 | 30–38 | 9–12 |
| 50 000, before | 135–146 | 99–134 | 11–17 | 47–57 |
| 50 000, after | 21–25 | 163–192 | 18–30 | 72–100 |
| 200 000, before | 413–434 | 317–360 | 9–13 | 220–240 |
| 200 000, after | 53–54 | 646–718 | 17–22 | 270–280 |

A compaction copies the kept bytes in runs of adjoining entities, up to a mebibyte at a time. Rewriting 500
of 50 000 posts per commit, 250 commits, two runs, milliseconds:

| Copy | Median commit | Slowest commit, a compaction |
| --- | --- | --- |
| One read per kept entity | 33–40 | 683–872 |
| Runs of adjoining entities | 28 | 58–136 |

Erasing what a commit replaced or deleted, against no erasure and against compacting on every such
commit; posts of about 280 characters, three alternating runs, median milliseconds per commit:

| Commit | No erasure | Erasure | Compaction on every such commit |
| --- | --- | --- | --- |
| Updating one of 1 000 | 8–12 | 16 | 13–14 |
| Updating one of 50 000 | 22 | 27–28 | 46–49 |
| Updating one of 200 000 | 55–56 | 61–63 | 135–146 |
| Deleting one of 200 000 | 53–58 | 61–65 | 136–139 |
| Updating 500 of 50 000 | 22–24 | 39–40 | 42–44 |

Eight commits at once: 44–46 commits per second without erasure, 35–37 with it, 22–24 with compaction;
none came back stale. The erasure's cost is mostly its flush to the disk, about 6 ms.

Walking the index in blocks against holding it as one array, the erasure in both; posts of about 240 bytes,
three alternating runs, milliseconds per one-entity commit:

| Entities | One array | Blocks of 256 lines | Blocks of 4096 lines | Blocks of 65 536 lines |
| --- | --- | --- | --- | --- |
| 5 000 | 18–20 | 17 | 16–17 | 16–17 |
| 50 000 | 28–29 | 18–20 | 18–21 | 19–20 |
| 200 000 | 63–66 | 30–32 | 28–33 | 30–33 |

The block size barely moves a commit; seeding, point reads and `All()` stay within the runs' spread of
the array. A commit no longer allocates two arrays of the whole index, which is what it saves.

## Consequences

- A commit parses and serialises the entities it changed alone. It still copies the index, 97 bytes per
  entity of the type, which is what grows with the type; an index in two levels would end that.
- A commit and `All()` hold one block of the index in memory, about 400 KB, however large the type. The
  limits lie in the format: the head counts up to 9 999 999 999 entities, an entity's body takes up to
  2 147 483 647 bytes, and an offset reaches 19 digits. `All()` hands back one dictionary, which holds
  about two billion entries at most; a commit holds its own changes.
- A commit that writes a whole type at once costs about twice what it did: it sorts its changes and merges
  them into the index.
- Reads open two files: a point read costs about 0,05 ms more, and `All()`, which reads the bodies in the
  same runs a compaction copies, up to 1,6 times as much.
- `IndexedEntityFile` refuses a directory holding `<Type>.entities` or `<Type>.json` beside no
  `<Type>.index`, the formats of ADR-0013 and of the backend before it.
- `FileMemoryTests` holds a commit to the stored form of the entities it leaves alone, through compaction
  as well.
- An erasure costs a write per replaced or deleted entity and one flush per type, inside the publication,
  so readers wait for it.
- Overwriting removes the bytes from the file. A copy-on-write file system or an SSD may keep the old blocks
  until it reuses them; the same holds for the bodies a compaction replaces.
- A commit that fails leaves the bodies it appended in the file, named by no index, until a compaction.
- `FileMemoryTests` holds a commit to leaving no trace of a deleted entity or an earlier state.
- A compacted type publishes two files, so a publication keeps every file it recorded even when a move
  fails part-way, and the next run finishes it (`FilePublicationTests`).

## Considered Options

- Rewriting the type's file on every commit — the shape before, 413–434 ms per one-entity commit at 200 000.
- A file per entity — `All()` took 4974 ms over 50 000 entities (ADR-0013).
- Compacting the type on every commit that replaces or deletes — the old bytes leave the file as well, at
  two to two and a half times the cost of erasing them (see below).
- An index in two levels, a small one rewritten per commit and merged into the large one now and then — a
  commit's cost would stop growing with the type; at 50 000 entities the index copy costs less than the
  commit's fixed cost of about 13 ms, so it waits for a type where it shows.
