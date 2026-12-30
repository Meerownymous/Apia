---
status: accepted
---

# A waiting publication goes before later reads

## Decision

On the file backend, a publication that waits for the readers' turn goes before every read that arrives after it. The
memory orders its own reads and publications with two locks in the process. They come before the lock file
`.apia.visible`.

- A **read** takes the first lock for a moment, then shares the second with the other reads (`SharedProcessGuard`).
- A **publication** keeps the first lock, so later reads wait. It takes the second one exclusively, then the lock file
  (`JoinedGuard`).

This amends [ADR-0012](0012-a-read-waits-for-a-publication.md), where a publication only found the turn free by chance.

## Why

If readers never paused, one of them always had `.apia.visible` open. A publication tried it every 5 ms and found it
taken. Commits fell from 229 a second to 2.

## Consequences

- A commit gets through even if readers never pause (`CommitsBesideReadersTests`).
- The order only applies within one memory. Readers of another memory or process on the same directory still meet a
  publication only at the lock file.
- Ram and Postgres keep their turns: Ram's one turn already serves its callers in order.

## Rejected

- A second lock file that a publication holds while it waits: readers share it, so the publication finds it taken too.
  Commits reached 26 a second, and point reads lost 29 %.
- Trying the lock file more often: no gain.
- Shared reads on Ram: point reads halved, and commits during a count stayed at 1 100 a second.

## Measured

20 000 likes, 8 writers and 8 readers for 4 s, Release, one run. Commits a second, then reads a second.

| File | Before | After |
| --- | --- | --- |
| only 8 writers | 229 | 229 |
| only 8 point readers | 25 659 | 25 286 |
| 8 writers and 8 point readers | 2, 24 980 | 180, 22 504 |
| 8 writers and 8 counts of their likes | 2, 2 626 | 44, 683 |

A count reads every like of its post inside the turn, and each commit adds likes to the post.
