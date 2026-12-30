---
status: accepted
---

# File commits that wait together share one flush

Amended by [ADR-0055](0055-a-flushed-file-commit-settles-what-its-log-replaced.md): replaced bytes are erased after the
flush.

## Decision

On the file backend, a commit appends its frame inside its turn and flushes the log afterwards.

- The flush takes a turn of the same guard, behind the commits that are waiting there (`FlushSharingCommitLog`).
- Every commit that asked before the flush began shares it (`LogFlushingCommit`).
- A commit answers `Committed` once its frame is on the disk.
- A log ends at the first frame whose checksum fails.

This amends [ADR-0023](0023-a-file-commit-is-one-frame-of-the-directorys-log.md), where each frame was flushed inside
its turn and only the last frame could be cut short.

## Why

A flush took 4 of the 5 ms of a commit. So File stayed at 230 commits a second, no matter how many writers were waiting.

## Consequences

- A reader can see a commit a few milliseconds before it is on the disk. If the app crashes in that time, the commit is
  lost, but its writer never got an answer.
- If a flush fails, it throws at every commit that shares it, and their frames stay in the log.
- A single writer commits as fast as before.
- A fresh memory checks the checksum of every frame it reads.

## Rejected

- Flushing outside every turn: an append waits for a running flush of the same file, so each flush only had one frame.
  Commits stayed at 231 a second.

## Measured

20 000 likes, 4 s each, Release, one run. Commits a second. "Before" is the run of
[ADR-0053](0053-a-waiting-publication-comes-ahead-of-later-reads.md) and the one before it.

| File | Before | After | No flush at all |
| --- | --- | --- | --- |
| 1 writer | 230 | 211 | 812 |
| 8 writers | 229 | 689 | 1 050 |
| 64 writers | 229 | 992 | 1 052 |
| 8 writers, read-change-commit | 204 | 634 | 884 |
| 8 writers with 8 point readers | 180 | 329 | |
| 8 point readers with 8 writers, reads | 22 504 | 20 857 | |
