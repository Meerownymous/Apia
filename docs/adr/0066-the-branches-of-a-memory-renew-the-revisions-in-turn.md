---
status: accepted
---

# The branches of a memory renew the revisions in turn

## Decision

The branches of one memory renew the revisions of an entity in turn. The first branch renews a revision picked at
random, the next one the revision after it, and so on round the 64.

This amends [ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md): a branch renewed one picked at random.

## Why

On Postgres two commits that renew the same revision at once collide. One waits for the other's `COMMIT`, and the
serializable transaction then refuses it. Eight writers that each picked at random met that way in one commit of
twenty.

Taken in turn, two commits of one memory renew the same revision only where more than 64 run at once.

## Consequences

- `StoreMemorizing` hands its branches one `RotatedRevisionIds`. `RevisionTurnTests` holds that 64 commits one after
  another renew 64 revisions, on every backend.
- Memories in other processes begin at a revision of their own picking, and may still meet.
- A query reads 64 revisions, as before.

## Rejected

- More revisions: 256 gave 6 % more saves and 19 % fewer decisions that count before they save, 1 024 gave 64 % fewer.

## Measured

Postgres, Release, macOS, 50 000 posts, eight writers, median of five rounds of 2 s, two runs. A second:

| Postgres | Picked at random | In turn |
| --- | --- | --- |
| Commits of one new post | 7 145, 7 217 | 7 766, 8 022 |
| Rollbacks per post saved | 0,05 | 0,00 |
| Read a post, change it, commit | 4 525, 4 537 | 4 806, 4 833 |

Decisions that count the posts of an author in a branch, then save one: 689 with 64 revisions, 559 with 256, 252
with 1 024.
