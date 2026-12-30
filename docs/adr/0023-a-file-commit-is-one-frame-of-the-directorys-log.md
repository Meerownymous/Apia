---
status: accepted
---

# A file commit appends one frame to the directory's log

Amended by [ADR-0054](0054-file-commits-that-wait-together-share-one-flush.md): commits that wait together share one
flush.

Amended by [ADR-0055](0055-a-flushed-file-commit-settles-what-its-log-replaced.md): the log holds 1 024 entities, and
its frames keep a checksum for each body.

Amended by [ADR-0077](0077-a-path-is-escaped-in-the-lines-of-a-publication.md): a path is escaped in its lines.

## Decision

A File commit appends one frame to the directory's log and flushes once. An id in the log is read from there, every
other id from the index.

The log is full at 256 changed entities or a mebibyte. If a commit would exceed that, it merges the log and its own
changes into the index and the bodies. The merge is a publication record, so it is still all or nothing.

This amends [ADR-0019](0019-a-file-commit-appends-what-it-changed.md): a commit only writes the index and the bodies
when it merges.

## Why

With ADR-0019, a commit flushed three or four times, about 4 ms each on macOS. It also copied the index. A log only
needs one flush per commit and one index copy per merge.

## Consequences

- A commit costs one flush, no matter how many entities are stored.
- A merging commit costs as much as a commit of ADR-0019, plus one flush.

## Rejected

- Fewer flushes with the files of ADR-0019: three would remain, about 12 ms.
- Only `fsync`, as SQLite does on macOS: a power cut can lose a confirmed commit.
- Commits that share one flush: they would wait inside the turn of
  [ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md).
- The whole index in memory: every memory would keep it, to save a few microseconds per read.

## Format

- `.apia.<generation>.log`: one frame per commit. A merge starts an empty log with the next generation.
- A frame has the commit's sequence, every saved entity with its bytes and every removed id. It ends with the steps that
  wait for readers and the first half of a SHA-256 over all of it.
- A frame only counts if it is complete and its checksum is right. Only the last frame can be cut short, so a reader
  only checks that one.
- `.apia.<generation>.reading`: the mark of a stream that reads that log. Old logs are deleted oldest first, once no
  stream reads them.
- The generation of a state is the sequence of the last commit that changed its entities.
- If an erasure still waits when the log is merged, it moves into the record, then into `.apia.deferred`.
- Replaced bytes are overwritten without a flush, after the point reads of earlier states end. The merge flushes them. A
  memory that starts anew repeats every erasure of the log.
- If the log of a memory is gone, the memory lists the directory to find the newest one.
- A commit of more than 256 entities goes straight to the merge.
- Every process that uses a directory needs a version that deletes old logs oldest first.
- A read opens the log together with the index under the readers' turn. `All()` streams the index, then what the log
  saved.
- A memory remembers what the log says: at most 256 entities and their places.

## Measured

Posts of about 240 bytes, Release, three alternating runs, before (PR #103, ee1d212) and after. 300 commits per
figure, so each figure has one merge. Milliseconds:

| Entities | Update one, median | Update one, p99 | Insert one, median | Seeding them in one commit | 200 point reads | `All()` |
| --- | --- | --- | --- | --- | --- | --- |
| 1 000, before | 16,9–17,2 | 52–54 | 13,0–13,7 | 15–17 | 29–31 | 9 |
| 1 000, after | 4,0–4,1 | 6–8 | 4,1–4,9 | 21–31 | 28–31 | 8 |
| 50 000, before | 19,4–20,0 | 26–79 | 16,0–17,0 | 88–115 | 23–35 | 82–86 |
| 50 000, after | 3,9–4,0 | 6–9 | 4,0 | 193–198 | 24–35 | 63–81 |
| 200 000, before | 30,0–30,7 | 41–43 | 26,3–27,2 | 359–425 | 26–36 | 242–293 |
| 200 000, after | 3,6–4,0 | 6–9 | 3,9–4,1 | 635–736 | 32–34 | 241–264 |

- Eight commits at once on 1 000 posts, five seconds: 54–58 commits a second before, 217–244 after.
- `F_FULLFSYNC` for 300 bytes: 4,0 ms, against 0,02 ms for the write alone.
- Seeding 200 000 with `DOTNET_TieredPGO=0`: 367–418 ms before, 322–328 ms after. So the seeding column above measures
  the JIT as much as the code.
- Four seedings of 200 000 in one process: 313–631 ms before, 332–668 ms after.
- `MethodImplOptions.AggressiveOptimization` on the merge: 5 % less time. We left it out of the code.
- Only `fsync`: 0,1–2 ms a commit.
- Listing a directory: 9 µs with five files. A point read takes 60 µs.
- Copying the index as in ADR-0019: 17–21 ms at 200 000 entities.
