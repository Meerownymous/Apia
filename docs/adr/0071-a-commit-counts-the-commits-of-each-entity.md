---
status: accepted
---

# A commit counts the commits of each seldom written entity

Amends guardrail 4 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md).

## Decision

A memory counts the commits that wrote each seldom written entity (`ICommitCounts`). Its store raises the count in
each commit that writes into it.

- The blueprint imprints each commit store with its counts (`IFeature.Imprinted`,
  [ADR-0080](0080-a-feature-decorates-the-store-of-its-entity.md)).
- Each commit of a bundle raises the count once ([ADR-0069](0069-postgres-commits-that-wait-together-write-as-one.md)).
  A Stale commit raises nothing.
- Ram and File keep each count as a `CommitCount` in a store.
- Postgres spreads each count over 64 rows of `apia_commit_counts`, and a raise upserts a random row in the batch of
  the commit.

## Why

We want to know if a seldom written entity was written since we last read it, without reading it again. We do not
want a commit to pay for a count that nobody reads.

## Consequences

- A Postgres commit sends one command more for each seldom written entity it writes.
- The first raise on Postgres creates the table and writes again (`CountTableCreatingCommit`).
- Every memory over one storage gives an entity `.SeldomWritten()` alike.

## Rejected

- A count of every entity: Postgres saved 9 230 posts a second where it saved 9 778.
- A count compared inside the commit: every two commits of one entity refused each other.
- One row for each entity: two commits of one entity would wait for each other.
- A count read through the Marten session: Marten repeats a command on a missing table three times.
- A list of counted entities in the blueprint: a blueprint answers nothing at run time.

## Measured

Commits a second of writers that each read and rewrite a post of their own, Debug, the same build with and without
the raise, alternating, three runs each, every entity counted:

| Backend | Writers | Without raise | With raise |
| --- | --- | --- | --- |
| Ram | 1 | 50 100–51 400 | 42 900–43 600 |
| Ram | 8 | 73 300–83 900 | 69 300–71 400 |
| File | 1 | 227–257 | 216–253 |
| File | 8 | 1 145–1 275 | 924–1 159 |
| Postgres | 1 | 1 082–1 159 | 1 096–1 128 |
| Postgres | 8 | 3 228–3 406 | 3 169–3 272 |

No run turned a commit Stale. Ram pays about 3 µs a commit, and File and Postgres stay within the spread of the runs.

`measurements/Comparison` on Postgres, operations a second, main without counts against a count of every entity:

| Operation | No entity counted | Every entity counted |
| --- | --- | --- |
| save | 9 778 | 9 230 |
| change | 5 699 | 5 356 |
