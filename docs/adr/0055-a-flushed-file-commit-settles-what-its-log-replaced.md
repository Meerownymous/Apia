---
status: accepted
---

# A flushed File commit settles what its log replaced

Amended by [ADR-0076](0076-an-entity-is-stored-under-its-full-name.md): frames start with `H`.

## Decision

On the file backend a commit appends its frame alone. Whoever flushes the log then erases the bytes that its frames
replaced, once for all commits that share the flush.

- A commit reads inside its own turn alone.
- The checksum of a frame takes the bodies of its entities as blank. Each body has a checksum of its own.
- An erased body leaves its frame whole where a later frame replaces the entity.
- The log is full at 1 024 changed entities or a mebibyte.
- A read by index streams past the readers' turn under the marks of
  [ADR-0023](0023-a-file-commit-is-one-frame-of-the-directorys-log.md), as `All()` does.

This amends ADR-0023 and [ADR-0054](0054-file-commits-that-wait-together-share-one-flush.md).

## Why

With ADR-0054 an erasure ran ahead of the flush, so a power cut could take an acknowledged entity. The erasure also
broke the checksum of its older frame. A memory that started afresh then ended the log there and lost every later
commit.

Each commit also waited for the readers' turn, beside counts most of its time.

## Consequences

- Replaced bytes stay in the log until the next flush.
- A stream that marks late is seen: marks are read inside the readers' turn.
- A merge writes up to four times the entities, a quarter as often.

## Rejected

- The bodies left out of every checksum: a spoiled entity would be read as a whole one.
- A log of 256 entities: merges took 47 % of the turn at 64 writers.

## Format

- A frame starts with `G`. Its checksum covers the frame with blank bodies.
- Each saved entity names the checksum of its body in a seventh field.
- Frames that start with `F` stay readable. Their checksum covers the bodies, so only the last one is checked.

## Measured

20 000 likes, 2 s each, Release, macOS, median of three runs that alternate between before (58ef142) and after. A second:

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
| 8 writers beside 8 point readers, commits then reads | 355, 21 640 | 646, 23 064 |
| 8 counts of their likes | 472 | 615 |
| 8 writers beside 8 counts, commits then counts | 31, 357 | 248, 477 |
| 8 writers in two memories over one directory | 574 | 737 |
| The same beside 8 point readers, commits then reads | 7, 18 844 | 43, 24 813 |

Profile of the turn at 64 writers, per commit, ahead of the larger log:

| Part | Before | After |
| --- | --- | --- |
| Whole turn | 0,99 ms | 0,62 ms |
| Reads and stages of the stores | 0,33 ms | 0,12 ms |
| Erasure | 0,18 ms in each commit | 1,6 ms in each shared flush, 76 for 4 775 commits |
| Merge | 34,5 ms each, 26 % of the turn | 38,6 ms each, 47 % of the turn |

- One writer alone waits 3,5 ms of its commit for the flush.
- Beside 8 counts a commit waited 18,5 ms for the readers' turn before.
- The reopened directory answered `NotFound` for an entity saved once and changed twice, at 58ef142.
