---
status: accepted
---

# A file commit appends one frame to the directory's log

## Decision

A File commit appends one frame to the directory's log, inside its turn. An id in the log is read from there, every
other id from the index.

- The flush comes after the turn. Every commit that asked before it began shares it. A commit answers `Committed` once
  its frame is on the disk.
- Whoever flushes the log then erases the bytes that it replaced.
- At 1 024 changed entities or a mebibyte, the log is full. The next commit merges it into the index and the bodies.

On the file backend, a point read searches the index of its entity and reads the bytes of that one entity.

## Why

A flush is most of a commit. With a log, each commit needs one, and waiting commits share it.

An erasure before the flush could destroy an acknowledged entity in a power cut.

## Consequences

- A commit costs one flush, no matter how many entities are stored.
- A reader can see a commit shortly before it is on the disk. A crash may lose it, but its writer never got an answer.
- A stream reads one fixed state.

## Rejected

- One JSON document for each kind, or a file per entity: Measured shows their times.
- Only `fsync`, as SQLite does on macOS: a power cut can lose a confirmed commit.
- Bodies without a checksum: a damaged entity would be read as a whole one.
- Compaction on every commit: twice as slow as an erasure.

## Format

- `.apia.<generation>.log`: one frame per commit. A merge starts an empty log with the next generation.
- A frame starts with `H`. It has the commit's sequence, every saved entity with its bytes and every removed id. It ends
  with the steps that wait for readers and the first half of a SHA-256.
- That checksum treats the bodies of the entities as blank. Each body has its own checksum, in the seventh field of its
  entity, so a damaged one is found. An erased body leaves its frame whole.
- A log ends at the first frame that is incomplete or whose checksum fails. A fresh memory checks every frame it reads.
- If a flush fails, it throws at every commit that shares it, and their frames stay in the log.
- `<Full name>.ids`: the index, a head line, then one fixed-width line of 97 bytes per entity, sorted by id: id,
  version, offset, length. The head has four numbers of 19 digits each: entity count, bytes of the bodies, generation of
  this state, generation of its bodies. The name is that of [ADR-0076](0076-an-entity-is-stored-under-its-full-name.md).
- `<Full name>.<generation>.bodies`: the entities, one JSON object per line. A body has up to 2 147 483 647 bytes.
- `<Full name>.<generation>.reading` and `.apia.<generation>.reading`: a mark that a stream keeps open. As long as it is
  open, the bytes of its state stay on the disk. Old logs are deleted oldest first, once no stream reads them.
- `.apia.deferred`: the erasures and deletions that wait for readers. Every later commit works through the list.
- A merge writes a record of its moves, flushes it and moves it into place. If a run finds a complete record, it
  finishes those moves first. An incomplete one is discarded.
- The log, the record and the list share one line format. A tab separates two fields, and a newline ends a line. The
  escape is the control character U+001B, followed by a letter: `e` for itself, `t` for a tab, `n` for a newline, `r`
  for a carriage return. Linux and macOS allow such paths. A line that names no change or step throws
  `InvalidOperationException`.
- A commit of more than 1 024 entities goes straight to the merge. A commit walks the index in blocks of 4 096 lines.
- A merge copies the live bodies, byte for byte, into bodies of a new generation once they take more than twice the
  bytes of the live entities.
- Replaced bytes are overwritten with spaces. A copy-on-write file system or an SSD may keep the old blocks until it
  reuses them.

## Measured

### One entity read through an index

50 000 posts, milliseconds:

| Shape | 200 point reads | 50 reads during 50 commits | `All()` |
| --- | --- | --- | --- |
| One JSON document | 9764 | 6129 | 59 |
| That document, kept in memory | 3 | 3714 | 59 |
| A file per entity | 39 | 253 | 4974 |
| 256 files, chosen by a hash of the id | 62 | 254 | 69 |
| One file that starts with the index | 8 | 3017 | 78 |

200 point reads that only need the index: 8 ms at 50 000 entities, 6 ms at 500 000.

### Index and bodies in files of their own

Three alternating runs each, milliseconds. Posts of about 240 bytes, before and after:

| Entities | One-entity commit | Saving them in one commit | 200 point reads | `All()` |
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

Eight commits at once: 44–46 commits a second without erasure, 35–37 with it, 22–24 with compaction. No commit was
stale. Flushing an erasure takes about 6 ms.

Walking the index, one-entity commit with erasure:

| Entities | One array | Blocks of 256 lines | Blocks of 4096 lines | Blocks of 65 536 lines |
| --- | --- | --- | --- | --- |
| 5 000 | 18–20 | 17 | 16–17 | 16–17 |
| 50 000 | 28–29 | 18–20 | 18–21 | 19–20 |
| 200 000 | 63–66 | 30–32 | 28–33 | 30–33 |

`All()` over 200 000 posts of about 280 characters, each measured in its own process:

| | Loaded into a dictionary first | Streaming |
| --- | --- | --- |
| Memory `All()` holds halfway through | 145–149 MB | 10 MB |
| `All()` over every post | 252–259 ms | 210–235 ms |
| One-entity commit while an `All()` is open, median | 30–32 ms | 31–32 ms |
| One-entity commit, 5 000 / 50 000 / 200 000 posts | 17 / 18–19 / 28–31 ms | 16–17 / 19–20 / 27–32 ms |

Working through the waiting steps, 400 one-entity commits on 1 000 users:

| | Inside the moves | After the moves |
| --- | --- | --- |
| Median commit, first 50, an `All()` open throughout | 18–19 | 12–13 |
| Median commit, last 50, an `All()` open throughout | 33–34 | 14–15 |
| All 400 commits, an `All()` open throughout | 10 247–10 499 | 4 858–5 028 |
| All 400 commits, no `All()` open | 6 383–7 059 | 6 376–6 722 |
| `All()` over 50 000 posts | 73–76 | 54–62 |

Further costs:

- A commit that writes all entities of a kind costs about twice as much as before, because it sorts and merges.
- A commit and `All()` keep one index block in memory, about 400 KB. `All()` also keeps up to a mebibyte of bodies.
- A point read opens two files and costs about 0,05 ms more. `All()` costs up to 1,6 times as much.
- An erasure costs one write per entity and one flush per kind of entity. The next commit waits for it.

### The log

Posts of about 240 bytes, Release, three alternating runs, before the log (PR #103, ee1d212) and after. 300 commits per
figure, so each figure has one merge. Milliseconds:

| Entities | Update one, median | Update one, p99 | Insert one, median | Saving them in one commit | 200 point reads | `All()` |
| --- | --- | --- | --- | --- | --- | --- |
| 1 000, before | 16,9–17,2 | 52–54 | 13,0–13,7 | 15–17 | 29–31 | 9 |
| 1 000, after | 4,0–4,1 | 6–8 | 4,1–4,9 | 21–31 | 28–31 | 8 |
| 50 000, before | 19,4–20,0 | 26–79 | 16,0–17,0 | 88–115 | 23–35 | 82–86 |
| 50 000, after | 3,9–4,0 | 6–9 | 4,0 | 193–198 | 24–35 | 63–81 |
| 200 000, before | 30,0–30,7 | 41–43 | 26,3–27,2 | 359–425 | 26–36 | 242–293 |
| 200 000, after | 3,6–4,0 | 6–9 | 3,9–4,1 | 635–736 | 32–34 | 241–264 |

- Eight commits at once on 1 000 posts, five seconds: 54–58 commits a second before, 217–244 after.
- `F_FULLFSYNC` for 300 bytes: 4,0 ms, against 0,02 ms for the write alone.
- Saving 200 000 with `DOTNET_TieredPGO=0`: 367–418 ms before, 322–328 ms after. So the saving column above measures the
  JIT as much as the code.
- Saving 200 000 four times in one process: 313–631 ms before, 332–668 ms after.
- `MethodImplOptions.AggressiveOptimization` on the merge: 5 % less time. We left it out of the code.
- Only `fsync`: 0,1–2 ms a commit.
- Listing a directory: 9 µs with five files. A point read takes 60 µs.
- Copying the index for each commit: 17–21 ms at 200 000 entities.

### Commits that share a flush

20 000 likes, 4 s each, Release, one run. Commits a second.

| File | Before | After | No flush at all |
| --- | --- | --- | --- |
| 1 writer | 230 | 211 | 812 |
| 8 writers | 229 | 689 | 1 050 |
| 64 writers | 229 | 992 | 1 052 |
| 8 writers, read-change-commit | 204 | 634 | 884 |
| 8 writers with 8 point readers | 180 | 329 | |
| 8 point readers with 8 writers, reads | 22 504 | 20 857 | |

### Erasing after the flush

Operations a second, 20 000 likes, 2 s each, Release, macOS. Median of three runs that alternate between before
(58ef142) and after:

| File | Before | After |
| --- | --- | --- |
| 1 writer | 207 | 238 |
| 8 writers | 680 | 1 216 |
| 64 writers | 1 011 | 2 684 |
| 8 writers that change entities | 670 | 1 183 |
| 1 writer, read-change-commit | 210 | 241 |
| 8 writers, read-change-commit | 633 | 1 073 |
| 1 point reader | 8 626 | 11 389 |
| 8 point readers | 25 887 | 26 310 |
| 8 writers and 8 point readers, commits then reads | 355, 21 640 | 646, 23 064 |
| 8 counts of their likes | 472 | 615 |
| 8 writers and 8 counts, commits then counts | 31, 357 | 248, 477 |
| 8 writers in two memories over one directory | 574 | 737 |
| The same with 8 point readers, commits then reads | 7, 18 844 | 43, 24 813 |

Profile of the turn at 64 writers, per commit, before the larger log:

| Part | Before | After |
| --- | --- | --- |
| Whole turn | 0,99 ms | 0,62 ms |
| Reads and stages of the stores | 0,33 ms | 0,12 ms |
| Erasure | 0,18 ms in each commit | 1,6 ms in each shared flush, 76 for 4 775 commits |
| Merge | 34,5 ms each, 26 % of the turn | 38,6 ms each, 47 % of the turn |

- With one writer, 3,5 ms of a commit are spent waiting for the flush.
- Before, a commit waited 18,5 ms for the readers' turn during 8 counts.
- At 58ef142, a reopened directory answered `NotFound` for an entity that was saved once and changed twice.

### Escaped paths

One commit deleted every second one of 50 000 posts, so 25 000 erasures go into the record. Release, macOS, 20 runs
each, median: 213 ms before, 230 ms after. Commits a second at 1, 8 and 64 writers didn't change.
