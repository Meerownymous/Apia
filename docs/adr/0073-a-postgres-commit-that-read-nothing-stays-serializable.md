---
status: accepted
---

# A Postgres commit that read nothing stays serializable

## Decision

A Postgres commit opens its transaction serializable, also where its branch read nothing (#86).

## Why

We want a racing commit to end the same on every backend. Read committed for a commit that read nothing gained nothing
we could measure.

## Consequences

- Three commits cannot pass each other in a cycle. A serializable commit A reads what B writes. C reads what B wrote
  and what A writes. With B at read committed, Postgres would commit all three, and Ram and File one Stale.
- A Postgres commit takes no pass over its staged changes ahead of the transaction.

## Rejected

- Read committed where a branch read nothing: commits a second stayed within the spread of the measurement.
- Read committed for every commit: 27 cases failed on Postgres
  ([ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md)).

## Measured

Postgres 16, Release, macOS, `FreshPostgresMemories`, on f4028200. Serializable and read committed alternate by the
second in one process. Medians of eight slices, two runs. Commits a second, serializable / read committed:

| Case | 1 writer | 8 writers | 64 writers |
| --- | --- | --- | --- |
| Save a new post, run 1 | 2 514 / 2 512 | 8 816 / 8 884 | 9 418 / 9 424 |
| Save a new post, run 2 | 2 432 / 2 476 | 8 712 / 8 699 | 9 672 / 9 669 |
| Read a post, rewrite it, run 1 | 1 308 / 1 306 | 4 334 / 4 298 | 5 794 / 5 818 |
| Read a post, rewrite it, run 2 | 1 274 / 1 270 | 4 242 / 4 302 | 5 536 / 5 532 |

Before bundling ([ADR-0069](0069-postgres-commits-that-wait-together-write-as-one.md)), on b418d1c2, a commit that read
nothing gained 10 % at eight writers and 20 to 25 % at sixty-four. Bundling and reads by key
([ADR-0065](0065-a-postgres-commit-reads-by-key.md)) took that cost away.
