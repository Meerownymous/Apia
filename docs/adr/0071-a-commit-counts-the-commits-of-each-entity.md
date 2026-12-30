---
status: accepted
---

# A memory counts the commits of each seldom written entity

Amends guardrail 4 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md).

## Decision

For each seldom written entity, a memory counts the commits that wrote it (`ICommitCounts`). The entity's store raises
the count in each commit that writes into it.

- The blueprint adds the counts to each commit store (`IFeature.Imprinted`,
  [ADR-0080](0080-a-feature-decorates-the-store-of-its-entity.md)).
- Each commit of a bundle raises the count once ([ADR-0069](0069-postgres-commits-that-wait-together-write-as-one.md)).
  A Stale commit raises nothing.
- Ram and File keep each count as a `CommitCount` in a store.
- Postgres spreads each count over 64 rows of `apia_commit_counts`. To raise it, the commit upserts a random row in its
  batch.

## Why

We want to know whether a seldom written entity has changed, without reading it again. If nobody reads a count, no
commit should pay for it.

## Consequences

- A Postgres commit sends one more command for each seldom written entity it writes.
- The first raise on Postgres creates the table and writes again (`CountTableCreatingCommit`).
- All memories over the same storage must agree on whether an entity is `.SeldomWritten()`.

## Rejected

- A count for every entity: Postgres saved 9 230 posts a second, compared to 9 778 without counts.
- Comparing a count inside the commit: any two commits of one entity refused each other.
- One row for each entity: two commits of one entity would wait for each other.
- Reading the count through the Marten session: Marten tries three times if the table is missing.
- A list of counted entities in the blueprint: a blueprint answers nothing at run time.

## Measured

Commits a second. Each writer reads and rewrites its own post. Debug, the same build with and without the raise,
alternating, three runs each, every entity counted:

| Backend | Writers | Without raise | With raise |
| --- | --- | --- | --- |
| Ram | 1 | 50 100–51 400 | 42 900–43 600 |
| Ram | 8 | 73 300–83 900 | 69 300–71 400 |
| File | 1 | 227–257 | 216–253 |
| File | 8 | 1 145–1 275 | 924–1 159 |
| Postgres | 1 | 1 082–1 159 | 1 096–1 128 |
| Postgres | 8 | 3 228–3 406 | 3 169–3 272 |

No run made a commit Stale. Ram pays about 3 µs per commit. On File and Postgres, the difference is within the spread of
the runs.

`measurements/Comparison` on Postgres, operations a second, main without counts compared to a count for every entity:

| Operation | No entity counted | Every entity counted |
| --- | --- | --- |
| save | 9 778 | 9 230 |
| change | 5 699 | 5 356 |
