---
status: accepted
---

# A file commit appends what it changed

On the file backend a commit writes the entities it changed and leaves every other entity's bytes where
they lie. A type keeps two files:

- `<Type>.index`: a head line with the entity count and the bytes their bodies take, then one fixed-width
  line per entity, sorted by id: id, version, offset, length.
- `<Type>.bodies`: the entities, one JSON object per line.

A commit appends its saved entities to `<Type>.bodies`, behind every byte the current index names, and
writes the new index beside the current one. The publication moves the index into place together with
every other type's files ([ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md),
[ADR-0012](0012-a-read-waits-for-a-publication.md)), so a commit across entity types stays all or nothing.
Until then a read follows the current index to the bytes it names. A commit that fails leaves bytes that
no index names.

Once the bodies hold more than twice the bytes of the live entities, the commit copies the live bodies
byte for byte into a new `<Type>.bodies` and publishes it with the index. Stored bytes come through a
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

## Consequences

- A commit parses and serialises the entities it changed alone. It still copies the index, 96 bytes per
  entity of the type, which is what grows with the type; an index in two levels would end that.
- A commit that writes a whole type at once costs about twice what it did: it sorts its changes and merges
  them into the index.
- Reads open two files: a point read costs about 0,05 ms more, and `All()`, which reads the bodies in the
  same runs a compaction copies, up to 1,6 times as much.
- `IndexedEntityFile` refuses a directory holding `<Type>.entities` or `<Type>.json` beside no
  `<Type>.index`, the formats of ADR-0013 and of the backend before it.
- `FileMemoryTests` holds a commit to the stored form of the entities it leaves alone, through compaction
  as well.
- A compacted type publishes two files, so a publication keeps every file it recorded even when a move
  fails part-way, and the next run finishes it (`FilePublicationTests`).

## Considered Options

- Rewriting the type's file on every commit — the shape before, 413–434 ms per one-entity commit at 200 000.
- A file per entity — `All()` took 4974 ms over 50 000 entities (ADR-0013).
- An index in two levels, a small one rewritten per commit and merged into the large one now and then — a
  commit's cost would stop growing with the type; at 50 000 entities the index copy costs less than the
  commit's fixed cost of about 13 ms, so it waits for a type where it shows.
