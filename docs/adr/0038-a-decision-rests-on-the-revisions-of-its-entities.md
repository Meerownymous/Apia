---
status: accepted
---

# A decision rests on the revisions of its entities

Amended by [ADR-0066](0066-the-branches-of-a-memory-renew-the-revisions-in-turn.md): the branches of a memory renew the revisions in turn.

Amended by [ADR-0084](0084-an-answer-compares-by-all-a-caller-reads.md): an answer compares by every value a caller can read.
Amended by [ADR-0085](0085-a-commit-asks-only-affected-questions-again.md): only the questions that read a written entity are asked again.

## Decision

`Revision<Post>(Guid Id)` is an entity that stands for all posts.

- A branch that saves or deletes a `Post` saves a `Revision<Post>` in the same write.
- A query asked in a branch reads the revisions of every entity it opens. The commit rests on those reads.
- Where a revision moved, the branch asks its queries again. A changed answer makes the outcome `Stale`. Where all
  hold, the branch commits once more.
- Posts have 64 revisions, and a branch renews one picked at random.

## Why

A revision is as indivisible as the write it stands for. Written apart, a reader sees the new revision over old
data.

## Consequences

- An aggregate's answer compares as a multiset, a projection's as its JSON in order.
- An answer that shows no values, such as a blob, is `Stale` once an entity it opened was written.
- Amends guardrails 3, 4, 7 and 8 of
  [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md).

## Rejected

- A single revision: every commit that writes a post writes one row.
- One table of all versions: an object for the question, a commit for the comparison.
- A log of commits for each entity: it grows, and its pruning conflicts.
- Every query asked again inside the transaction: every commit pays for it.

## Measured

Commits a second, disjoint commits of posts on Postgres, pool of 12, 400 commits, two or three runs each:

| Writers | Before | A single revision | 64 revisions |
| --- | --- | --- | --- |
| 1 | 782–1 298 | 447–913 | 1 151–1 158 |
| 8 | 1 349–1 896 | 466–570 | 1 506–1 624 |
| 32 | 1 441–1 777 | 269–322 | 1 513–1 732 |

Milliseconds per commit at 5 000 posts, the better of two runs. Main protects reads by id alone.

| Commit | Backend | Main | One table | Revisions |
| --- | --- | --- | --- | --- |
| counts what nobody writes, 1 writer | File | 6.4 | 9.6 | 8.4 |
| | Postgres | 6.7 | 8.3 | 7.5 |
| counts what all write, 64 writers | File | 3.2 | 10.4 | 9.5 |
| | Postgres | 3.2 | 11.6 | 10.0 |
| reads `All`, 1 writer | File | 7.8 | 12.1 | 10.7 |
| | Postgres | 6.3 | 11.7 | 10.2 |
| saves alone, 64 writers | File | 2.8 | 4.4 | 4.5 |
| | Postgres | 0.18 | 0.21 | 0.23 |

Ram stays within 3 ms for each of them.
