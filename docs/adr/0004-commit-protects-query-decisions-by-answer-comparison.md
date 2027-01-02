---
status: accepted
---

# A commit protects query decisions by comparing answers

## Decision

A commit is Stale if a question of its branch would now have a different answer. The branch remembers every question
asked through its memory, with its answer: aggregates, projections, `All` and `Matching` reads. Seven guardrails apply:

| # | Guardrail |
| --- | --- |
| 1 | The comparison and the write happen in one atomic step ([ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md)). |
| 2 | A question asked again sees the branch's staged changes as they were when it was first asked. |
| 3 | Answers are compared by every value that a caller can read ([ADR-0084](0084-an-answer-compares-by-all-a-caller-reads.md)). Queries are deterministic. |
| 4 | A question is asked again if an entity that its query read has been written since ([ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md)). |
| 5 | Stale names the query. |
| 6 | If a warp answered a question, it is asked again through that warp ([ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md)). |
| 7 | Questions are asked again before the atomic step. Inside it, only reads by id and revisions are compared. |

## Why

It wasn't enough to protect reads by id. Two branches each counted 99 bookings for 100 seats, and both booked. Two
branches both took the same free username.

## Consequences

- Each question asked again makes a commit slower.
- Commits that compete for the same entities run one after another.
- Likes, posts and follows stay cheap: they read by id or create new ids.
- The research is in `docs/research/query-read-conflict-detection.md`.

## Rejected

- PostgreSQL SERIALIZABLE for the whole branch: only Postgres has it
  ([ADR-0005](0005-every-backend-behaves-the-same.md)).
- Predicate validation: it can't see what a warp read.
- Every rule on one entity that is read by id: naive code would be silently wrong. We still recommend it for hot
  invariants.
