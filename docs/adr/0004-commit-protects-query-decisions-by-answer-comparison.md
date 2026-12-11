---
status: accepted
---

# A commit protects query decisions by comparing answers

A commit goes stale when a query its branch asked would now answer differently. The branch remembers every question asked through its memory (aggregates, projections, raw `All` and `Matching` reads) with its answer, asks again at commit on the same path, warp included, and compares. Value-based validation at query granularity; see docs/research/query-read-conflict-detection.md.

## Why

Protecting reads by id alone let two branches each count 99 bookings for 100 seats and both book, or both take a free username.

## Guardrails

1. **One step**: asking again, comparing and writing are atomic.
2. **Own changes frozen**: asking again sees the branch's staged changes as they were at the first ask.
3. **Canonical comparison**: answers compare by canonical serialisation or its hash, order-independent unless the query sets an order. Queries are deterministic. Amended by [ADR-0038](0038-a-type-version-is-written-with-the-commit.md).
4. **Only affected queries**: each entity type has a commit counter; a question is asked again when a type its query opened was written since. Amended by [ADR-0038](0038-a-type-version-is-written-with-the-commit.md).
5. **Stale names the query**.
6. **Postgres warps** asked again run inside the commit transaction. Amended by [ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md).
7. **Locks follow reads**: query decisions lock their declared types, in a fixed order. Reads by id and fresh ids take no lock. Amended by [ADR-0009](0009-the-one-commit-step-is-the-mediums-own.md) and [ADR-0038](0038-a-type-version-is-written-with-the-commit.md).
8. **Two stages**: questions are asked again before the lock; inside it, commit counters are compared. Amended by [ADR-0038](0038-a-type-version-is-written-with-the-commit.md).

## Considered Options

- PostgreSQL SERIALIZABLE for the whole branch — Postgres only (ADR-0005).
- Predicate validation — blind to what a warp read; a later optimisation for large raw scans.
- Every rule on one entity read by id — naive code would be silently wrong; stays the recommended modelling for hot invariants.

## Consequences

- Commits competing for the same entity types run one after another.
- A commit costs the questions it asks again.
- Commits that read by id or create fresh ids stay lock-free, so likes, posts and follows stay cheap.
