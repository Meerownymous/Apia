---
status: accepted
---

# A Postgres memory reads on a replica

## Decision

`PostgresMemory` takes two Marten document stores. Its recall reads the first, and its memorizing reads and commits
through the second.

- A memory of one document store reads and commits through it on both sides, as before.
- The memory holds both stores to the id member each identity names.

## Why

A reporting service reads far more than it writes. A document store over a read replica takes the reads of the recall
off the primary.

## Consequences

- A branch reads on the primary, and the recall reads as current as the replica, scopes included.
- The recall creates each missing mapped table on the primary
  ([ADR-0060](0060-a-point-read-on-postgres-sends-one-command.md)), and replication carries it over.
- An entity mapped on first use creates its table at its own read. Over a replica, both stores map it ahead.
- A replica that lags behind a new table refuses the first read of its entity until it catches up.
- A warp keeps the store it was made of. A commit asks its queries again, so a warp is made of the primary's store.

## Rejected

- A replica's store with `AutoCreate.None`: the first read of an entity whose table the primary lacked threw.
- Branches that read on the replica: a lagging replica shows an entity a commit has replaced. The commit answers
  `Stale`, and `RetryingCommit` commits again until the replica catches up.

## Measured

Postgres 16 in Docker on macOS, Release, 5 000 `Post` documents, three runs each of main (636d0286) and this change,
alternating. Other suites ran against the same server. The two stores stand over one database, so the numbers show
what a second store costs.

| A second | Before | After, one store | After, two stores |
| --- | --- | --- | --- |
| Point reads, one at a time | 3 241 – 3 809 | 3 475 – 4 078 | 3 524 – 3 981 |
| Point reads, 8 at once | 12 560 – 14 145 | 13 119 – 16 387 | 14 301 – 15 569 |
| Point reads, 64 at once | 17 233 – 18 073 | 17 931 – 18 585, once 7 897 | 17 533 – 18 468 |
| Commits of one post, one at a time | 1 924 – 1 948 | 1 637 – 2 018 | 1 925 – 2 001 |
| Commits of one post, 8 at once | 4 043 – 4 190 | 4 281 – 4 903 | 3 768 – 4 177 |

- A stream of the 5 000 posts took 9,1 – 9,3 ms with one store, and 13,4 – 15,2 ms with two over twenty streams.
- The first stream builds Marten's storage of `Post` in the store of the recall. After one stream to warm up, the two
  stores took 10,3 ms, and one store 9,5 ms.
