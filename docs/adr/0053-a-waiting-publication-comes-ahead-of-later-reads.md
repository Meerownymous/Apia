---
status: accepted
---

# A waiting publication comes ahead of later reads

## Decision

On the file backend a publication that waits for the readers' turn comes ahead of every read that arrives after it.
The memory orders its own reads and publications by two locks in the process, ahead of the lock file `.apia.visible`.

- A **read** takes the first lock for a moment, then shares the second with the other reads (`SharedProcessGuard`).
- A **publication** keeps the first lock, so later reads wait. It takes the second alone, then the lock file
  (`JoinedGuard`).

This amends [ADR-0012](0012-a-read-waits-for-a-publication.md), where a publication found the turn free by chance.

## Why

Readers that never pause kept `.apia.visible` open between them. A publication tried it every 5 ms and found it
taken. Commits fell from 229 a second to 2.

## Consequences

- A commit goes out beside readers that never pause (`CommitsBesideReadersTests`).
- The order holds within one memory. Readers of another memory or process over the same directory meet a
  publication at the lock file alone, as before.
- Ram and Postgres keep their turns: Ram's one turn already serves its callers in order.

## Rejected

- A second lock file that a publication holds while it waits: readers pass it shared, so the publication finds
  it taken too. Commits reached 26 a second, and point reads lost 29 %.
- Sooner tries of the lock file: no gain.
- Shared reads on Ram: point reads halved, and commits beside a count stayed at 1 100 a second.

## Measured

20 000 likes, 8 writers and 8 readers for 4 s, Release, one run. Commits a second, then reads a second.

| File | Before | After |
| --- | --- | --- |
| 8 writers alone | 229 | 229 |
| 8 point readers alone | 25 659 | 25 286 |
| 8 writers beside 8 point readers | 2, 24 980 | 180, 22 504 |
| 8 writers beside 8 counts of their likes | 2, 2 626 | 44, 683 |

A count reads every like of its post inside the turn, and the post grows by each commit.
