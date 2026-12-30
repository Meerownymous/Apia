---
status: accepted
---

# The branches of a memory renew the revisions in turn

## Decision

The branches of one memory renew the revisions of an entity in turn. The first branch picks a revision at random and
renews it. The next branch renews the one after it, and so on around all 64.

This amends [ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md): before, each branch renewed a
revision picked at random.

## Why

On Postgres, two commits collide if they renew the same revision at once. One waits for the other's `COMMIT`, and then
Postgres refuses its serializable transaction. When eight writers each picked at random, this happened in one of twenty
commits.

When they take turns, two commits of one memory only renew the same revision if more than 64 run at once.

## Consequences

- `StoreMemorizing` gives all its branches the same `RotatedRevisionIds`. `RevisionTurnTests` checks on every backend
  that 64 commits in a row renew 64 revisions.
- Memories in other processes start at a random revision of their own, so they may still collide.
- A query reads 64 revisions, as before.

## Rejected

- More revisions: 256 gave 6 % more saves, but 19 % fewer decisions that count before they save. 1 024 gave 64 % fewer.

## Measured

Postgres, Release, macOS, 50 000 posts, eight writers, median of five rounds of 2 s, two runs. Operations a second:

| Postgres | Picked at random | In turn |
| --- | --- | --- |
| Commits of one new post | 7 145, 7 217 | 7 766, 8 022 |
| Rollbacks per post saved | 0,05 | 0,00 |
| Read a post, change it, commit | 4 525, 4 537 | 4 806, 4 833 |

Decisions that count the posts of an author in a branch and then save one: 689 with 64 revisions, 559 with 256, 252 with
1 024.
