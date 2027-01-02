---
status: accepted
---

# A decision depends on the revisions of its entities

## Decision

`Revision<Post>(Guid Id)` is an entity that stands for all posts. Posts have 64 revisions.

- A branch that saves or deletes a `Post` also saves a `Revision<Post>` in the same write.
- For each query, a branch notes the entities it read and their revisions. The commit depends on those reads.
- If a revision moved, the commit asks the queries again that read its entity. If an answer changed, the outcome is
  `Stale`. Otherwise the branch commits again.
- The branches of one memory renew the 64 revisions in turn, from a random one on.

## Why

If we wrote a revision separately from its data, a reader could see the new revision with old data.

On Postgres, two commits collide if they renew the same revision at once.

## Consequences

- Aggregates compare as a multiset, projections in order.
- An answer without values, such as a blob, is `Stale` once an entity it opened was written.
- A query reads 64 revisions.
- Memories in different processes may still collide.

## Rejected

- A single revision: every commit that writes a post writes the same row.
- More revisions: 256 gave 6 % more saves, but 19 % fewer decisions that count before they save.
- A random revision for each branch: with eight writers, one of twenty commits collided.
- Separate revisions for each question: ten questions would read 640.
- A log of commits for each entity: pruning it causes conflicts.
- Asking every query again inside the transaction: every commit pays for it.

## Measured

Each branch renews a random revision here:

Commits a second on Postgres. The commits write different posts. Pool of 12, 400 commits, two or three runs each:

| Writers | Before | A single revision | 64 revisions |
| --- | --- | --- | --- |
| 1 | 782–1 298 | 447–913 | 1 151–1 158 |
| 8 | 1 349–1 896 | 466–570 | 1 506–1 624 |
| 32 | 1 441–1 777 | 269–322 | 1 513–1 732 |

Milliseconds per commit at 5 000 posts, the better of two runs. Main only protects reads by id.

| Commit | Backend | Main | One table | Revisions |
| --- | --- | --- | --- | --- |
| counts what nobody writes, 1 writer | File | 6.4 | 9.6 | 8.4 |
| | Postgres | 6.7 | 8.3 | 7.5 |
| counts what all write, 64 writers | File | 3.2 | 10.4 | 9.5 |
| | Postgres | 3.2 | 11.6 | 10.0 |
| reads `All`, 1 writer | File | 7.8 | 12.1 | 10.7 |
| | Postgres | 6.3 | 11.7 | 10.2 |
| only saves, 64 writers | File | 2.8 | 4.4 | 4.5 |
| | Postgres | 0.18 | 0.21 | 0.23 |

Each of them takes at most 3 ms on Ram.

### Revisions in turn

Postgres, Release, macOS, 50 000 posts, eight writers, median of five rounds of 2 s, two runs. Operations a second:

| Postgres | Picked at random | In turn |
| --- | --- | --- |
| Commits of one new post | 7 145, 7 217 | 7 766, 8 022 |
| Rollbacks per post saved | 0,05 | 0,00 |
| Read a post, change it, commit | 4 525, 4 537 | 4 806, 4 833 |

Decisions that count the posts of an author in a branch and then save one: 689 with 64 revisions, 559 with 256, 252 with
1 024.

### Only the affected questions

Release, macOS, 5 000 entities of each kind. A branch counts one kind that another branch wrote, and more kinds that
nobody wrote. Median milliseconds of the commit over 20 commits, the range of two to four runs, before → after:

| Unwritten kinds | Ram | File | Postgres |
| --- | --- | --- | --- |
| 0 | 1.1–1.6 → 1.1–1.6 | 6.4–8.9 → 5.5–8.9 | 6.0–12.8 → 5.8–12.7 |
| 1 | 2.8–2.9 → 1.6 | 12.1–13.0 → 8.9–9.0 | 23.4–23.5 → 13.4–13.7 |
| 4 | 3.2–3.5 → 1.7 | 29.0–33.0 → 9.0–10.0 | 24.5–24.9 → 9.8–14.3 |
| 8 | 4.3–5.9 → 1.3–1.7 | 30.1–41.7 → 7.0–12.0 | 43.1–44.7 → 8.8–9.5 |
| 8, without a conflict | 0.1 → 0.1 | 3.9–4.5 → 4.1–4.8 | 1.2–1.4 → 1.1–1.9 |
