---
status: accepted
---

# A commit counts the commits of each entity

Amends guardrail 4 of [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md).

## Decision

A memory counts, for each entity, the commits that wrote it (`ICommitCounts`). A commit raises the count along with
its writes.

- Each commit renews one revision of every entity it writes. The raise counts these revisions: one for each commit,
  bundled or not ([ADR-0069](0069-postgres-commits-that-wait-together-write-as-one.md)).
- A commit that writes nothing raises nothing, and so does a Stale one.
- Ram and File keep each count as a `CommitCount` entity in a store of their own (`StoreCommitCounts`).
- Postgres keeps the counts in the table `apia_commit_counts`, each spread over 64 rows. A raise is an upsert of a row
  picked at random, in the batch of the commit.
- A memory hands its stores and the counts to the features of each entity (`IFeature.Imprinted`).

## Why

We want to know if an entity was written since we last read it, without reading it again.

## Consequences

- A Postgres commit sends one command more for each entity it writes, in the same batch.
- The first commit of a Postgres memory creates the table on a connection of its own (`CountTableCreatingCommit`).
- The recall reads its counts where it reads its entities.

## Rejected

- A count compared inside the commit: one Postgres row for an entity made every two commits of it refuse each other.
- One row for each entity: two commits of one entity would wait for each other.
- A count read through the Marten session: Marten repeats a command on a missing table three times.

## Measured

Commits a second of writers that each read and rewrite a post of their own, Debug, the same build with and without
the raise, alternating, three runs each:

| Backend | Writers | Without raise | With raise |
| --- | --- | --- | --- |
| Ram | 1 | 50 100–51 400 | 42 900–43 600 |
| Ram | 8 | 73 300–83 900 | 69 300–71 400 |
| File | 1 | 227–257 | 216–253 |
| File | 8 | 1 145–1 275 | 924–1 159 |
| Postgres | 1 | 1 082–1 159 | 1 096–1 128 |
| Postgres | 8 | 3 228–3 406 | 3 169–3 272 |

No run turned a commit Stale. Ram pays about 3 µs a commit, and File and Postgres stay within the spread of the runs.
