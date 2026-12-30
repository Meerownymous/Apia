---
status: accepted
---

# A commit protects query decisions by comparing answers

Amended by [ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md): reads by id are checked inside the commit step.
Amended by [ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md): the commit counters are now revisions,
entities that the commit relies on.
Amended by [ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md): a Postgres warp is asked again before the
commit's transaction.
Amended by [ADR-0071](0071-a-commit-counts-the-commits-of-each-entity.md): a commit counts the commits of each seldom written entity.
Amended by [ADR-0084](0084-an-answer-compares-by-all-a-caller-reads.md): answers compare by every value a caller can read.
Amended by [ADR-0085](0085-a-commit-asks-only-affected-questions-again.md): each question knows the entities it read, as
guardrail 4 requires.

## Decision

A commit is stale if a query that its branch asked would now answer differently. The branch remembers every question
asked through its memory, with its answer: aggregates, projections, `All` and `Matching` reads. At commit, it asks each
question again in the same way, warp included, and compares. Eight guardrails apply:

| # | Guardrail |
| --- | --- |
| 1 | Asking again, comparing and writing happen in one atomic step. |
| 2 | A question asked again sees the branch's staged changes as they were when it was first asked. |
| 3 | Answers are compared by their canonical serialisation or its hash. Their order only counts if the query sets one. Queries are deterministic. |
| 4 | Each entity has a commit counter. A question is asked again if an entity that its query opened has been written since. |
| 5 | Stale names the query. |
| 6 | A Postgres warp asked again runs inside the commit transaction. |
| 7 | A decision based on a query locks the entities it declares, in a fixed order. Reads by id and new ids take no lock. |
| 8 | Questions are asked again before the lock. Inside the lock, only commit counters are compared. |

## Why

It wasn't enough to protect reads by id. Two branches each counted 99 bookings for 100 seats, and both booked. Two
branches both took the same free username.

## Consequences

- Commits that compete for the same entities run one after another.
- Each question asked again makes a commit slower.
- Likes, posts and follows stay cheap: they read by id or create new ids, without a lock.
- The research is in `docs/research/query-read-conflict-detection.md`.

## Rejected

- PostgreSQL SERIALIZABLE for the whole branch: only Postgres has it
  ([ADR-0005](0005-every-backend-behaves-the-same.md)).
- Predicate validation: it can't see what a warp read.
- Every rule on one entity that is read by id: naive code would be silently wrong. We still recommend it for hot
  invariants.
