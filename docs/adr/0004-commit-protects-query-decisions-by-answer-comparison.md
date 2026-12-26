---
status: accepted
---

# A commit protects query decisions by comparing answers

Amended by [ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md): reads by id are checked inside the commit step.
Amended by [ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md): the commit counters are revisions, entities the commit rests on.
Amended by [ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md): a Postgres warp is asked again ahead of the commit's transaction.
Amended by [ADR-0071](0071-a-commit-counts-the-commits-of-each-entity.md): a commit counts the commits of each seldom written entity.
Amended by [ADR-0084](0084-an-answer-compares-by-all-a-caller-reads.md): answers compare by every value a caller can read.
Amended by [ADR-0085](0085-a-commit-asks-only-affected-questions-again.md): each question knows the entities it read, as guardrail 4 asks.

## Decision

A commit is stale when a query its branch asked would now answer differently. The branch remembers every question
asked through its memory, with its answer: aggregates, projections, `All` and `Matching` reads. At commit it asks
each again on the same path, warp included, and compares. Eight guardrails hold:

| # | Guardrail |
| --- | --- |
| 1 | Asking again, comparing and writing are one atomic step. |
| 2 | Asking again sees the branch's staged changes as they were at the first ask. |
| 3 | Answers compare by canonical serialisation or its hash, in any order unless the query sets one. Queries are deterministic. |
| 4 | Each entity has a commit counter. A question is asked again when an entity its query opened was written since. |
| 5 | Stale names the query. |
| 6 | A Postgres warp asked again runs inside the commit transaction. |
| 7 | Query decisions lock the entities they declare, in a fixed order. Reads by id and fresh ids take no lock. |
| 8 | Questions are asked again before the lock. Inside it, commit counters are compared. |

## Why

Protection by id alone failed. Two branches each counted 99 bookings for 100 seats, and both booked. Two branches
both took a free username.

## Consequences

- Commits that compete for the same entities run one after another.
- A commit costs the questions it asks again.
- Likes, posts and follows stay cheap: they read by id or create fresh ids, without a lock.
- The research is in `docs/research/query-read-conflict-detection.md`.

## Rejected

- PostgreSQL SERIALIZABLE for the whole branch: Postgres only ([ADR-0005](0005-every-backend-behaves-the-same.md)).
- Predicate validation: blind to what a warp read.
- Every rule on one entity read by id: naive code would be silently wrong. It stays the advice for hot invariants.
