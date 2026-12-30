---
status: accepted
---

# A decision depends on the revisions of its entities

Amended by [ADR-0066](0066-the-branches-of-a-memory-renew-the-revisions-in-turn.md): the branches of a memory renew the
revisions in turn.

Amended by [ADR-0084](0084-an-answer-compares-by-all-a-caller-reads.md): an answer compares by every value a caller can
read.
Amended by [ADR-0085](0085-a-commit-asks-only-affected-questions-again.md): only the questions that read a written
entity are asked again.

## Decision

`Revision<Post>(Guid Id)` is an entity that stands for all posts.

- A branch that saves or deletes a `Post` also saves a `Revision<Post>` in the same write.
- A query in a branch reads the revisions of every entity it opens. The commit depends on those reads.
- If a revision moved, the branch asks its queries again. If an answer changed, the outcome is `Stale`. If all are the
  same, the branch commits again.
- Posts have 64 revisions, and a branch renews a random one.

## Why

If we wrote a revision separately from its data, a reader could see the new revision with old data.

## Consequences

- Aggregates compare as a multiset, projections as their JSON, in order.
- An answer that shows no values, such as a blob, is `Stale` once an entity it opened was written.
- Amends guardrails 3, 4, 7 and 8 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md).

## Rejected

- A single revision: every commit that writes a post writes the same row.
- One table of all versions: it takes an object for the question and a commit for the comparison.
- A log of commits for each entity: it grows, and pruning causes conflicts.
- Asking every query again inside the transaction: every commit pays for it.

## Measured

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
