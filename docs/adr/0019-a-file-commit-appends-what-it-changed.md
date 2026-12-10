---
status: accepted
---

# A file commit appends what it changed

On the file backend a commit appends the entities it changed, and the bodies of every other entity stay in
place until a compaction copies them. A type keeps two files:

- `<Type>.index`: a head line with the entity count, the bytes their bodies take, the generation of this
  state and the generation of the bodies it names, each in 19 digits, then one fixed-width line per entity,
  sorted by id: id, version, offset, length.
- `<Type>.<generation>.bodies`: the entities, one JSON object per line.

A commit appends its saved entities to the bodies the current index names, behind every byte that index
names, and writes the new index beside the current one, one generation on. It walks the old index front to
back a block of 4096 lines at a time, merges its changes in, which it sorts by id, and writes each block of
the new index as it goes; the head goes in last. The publication moves the index into place together with
every other type's files ([ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md),
[ADR-0012](0012-a-read-waits-for-a-publication.md)), so a commit across entity types stays all or nothing.
Until then a read follows the current index to the bytes it names. A commit that fails leaves bytes that
no index names.

`All()` streams. Under the read turn it opens the index, the bodies that index names and a mark file,
`<Type>.<generation>.reading`, for the state's generation, and lets go of the turn. It then reads that
state block by block while commits go ahead, and closes all three when the stream ends. A publication
moves new files into place and leaves the files of every earlier state as they are.

What a commit replaced or deleted waits for the readers of the states that named it. The publication
writes a record of its moves and of every step that waits, its own and the ones kept before, beside its
target, flushes it to the disk and moves it into place, so a record stands whole or not at all. Readers
wait while it moves the files; the record then moves over `.apia.deferred` and becomes the list of steps
that wait. A record the system refuses to move throws. After the readers go on, still inside the commit's
turn, the publication settles that list: once no reader holds the mark of a step's generation or of an
earlier one, it overwrites the replaced bytes with spaces, deletes bodies a compaction replaced, and
deletes the marks of states nobody reads. It lists the marks of a type once and learns that a mark is free
by opening it alone, which fails while any reader holds it, in this process or another. What still waits
it writes beside the list and moves over it, so the list, too, stands whole. Every later commit, of this
memory or of a fresh one over the directory, settles the list. An earlier state and a deleted entity
therefore leave the files with the first commit after the last stream reading them ends; with no stream
open, they leave with the commit that ends them. A run that finds a record finishes its moves first.

A commit that finds the bodies holding more than twice the bytes of the live entities copies the live
bodies byte for byte into bodies of the new generation, in the same walk, and publishes them with the
index. Stored bytes come through a compaction unchanged, and the cost of a change stays constant on
average. Bodies of their own generation keep every late erasure on the bodies its state named: a deferred
erasure or a replayed record finds the same bytes, dead in every later state, or a file already gone.

This amends [ADR-0013](0013-a-point-read-costs-the-index-and-the-entity.md): its index moves into a file
of its own, and a point read still costs the index and the one entity.

Amended by [ADR-0023](0023-a-file-commit-is-one-frame-of-the-directorys-log.md): a commit appends one frame
to the directory's log, and the walk above writes the index and bodies when a commit merges the log into
them.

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

Streaming `All()` from a fixed state against reading the type into one dictionary first; posts of about
280 characters, 200 000 of them, three alternating runs, each measurement in a process of its own:

| | Dictionary first | Streaming |
| --- | --- | --- |
| Memory `All()` holds halfway through | 145–149 MB | 10 MB |
| `All()` over every post | 252–259 ms | 210–235 ms |
| One-entity commit while an `All()` stands open, median | 30–32 ms | 31–32 ms |
| One-entity commit, 5 000 / 50 000 / 200 000 posts | 17 / 18–19 / 28–31 ms | 16–17 / 19–20 / 27–32 ms |

Neither shape makes a commit wait for a reader: the dictionary is filled before the first entity goes out,
the stream holds no turn while it reads.

Settling after the moves with one listing of marks per type, against settling inside the moves with one
listing per generation; 400 one-entity commits on 1 000 users, three alternating runs, milliseconds:

| | Inside the moves | After the moves |
| --- | --- | --- |
| Median commit, first 50, an `All()` open throughout | 18–19 | 12–13 |
| Median commit, last 50, an `All()` open throughout | 33–34 | 14–15 |
| All 400 commits, an `All()` open throughout | 10 247–10 499 | 4 858–5 028 |
| All 400 commits, no `All()` open | 6 383–7 059 | 6 376–6 722 |
| `All()` over 50 000 posts | 73–76 | 54–62 |

Inside the moves every commit beside an open stream grew by one listing; after them it costs the same from
the first commit to the last.

## Consequences

- A commit parses and serialises the entities it changed alone. It still copies the index, 97 bytes per
  entity of the type, which is what grows with the type; an index in two levels would end that, and
  [ADR-0023](0023-a-file-commit-is-one-frame-of-the-directorys-log.md) builds it from the index and the log.
- A commit and `All()` hold one block of the index in memory, about 400 KB, however large the type, and
  `All()` holds the run of bodies it reads, up to a mebibyte. The format counts entities, bytes and
  generations in 19 digits, a long's widest, and an entity's body takes up to 2 147 483 647 bytes; beyond
  that the disk sets the limit. A commit holds its own changes.
- A commit beside an open `All()` goes ahead; the reader holds its mark alone.
- A stream left open keeps the bytes of its state on the disk, and a stream dropped without being disposed
  keeps them until the garbage collector closes its files.
- Every commit with steps that wait lists the marks of their types once and tries the ones of their
  generations, and a type with a stream open over many commits gathers one line per replaced entity in
  `.apia.deferred` until that stream ends.
- A commit that writes a whole type at once costs about twice what it did: it sorts its changes and merges
  them into the index.
- Reads open two files: a point read costs about 0,05 ms more, and `All()`, which reads the bodies in the
  same runs a compaction copies, up to 1,6 times as much.
- `IndexedEntityFiles` refuses a directory holding `<Type>.entities` or `<Type>.json` beside no
  `<Type>.index`, the formats of ADR-0013 and of the backend before it.
- `FileMemoryTests` holds a commit to the stored form of the entities it leaves alone, through compaction
  as well.
- An erasure costs a write per replaced or deleted entity and one flush per type, inside the commit's turn
  and after the readers have gone on, so the next commit waits for it and a read does not. Amended by
  [ADR-0026](0026-a-commit-removes-and-erases-many-entities-together.md): adjoining entities share one write.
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
  two to two and a half times the cost of erasing them.
- An index in two levels, a small one rewritten per commit and merged into the large one now and then — a
  commit's cost would stop growing with the type; at 50 000 entities the index copy costs less than the
  commit's fixed cost of about 13 ms, so it waits for a type where it shows. ADR-0023 takes it, with the
  log as the small level, once the fixed cost has gone too.
