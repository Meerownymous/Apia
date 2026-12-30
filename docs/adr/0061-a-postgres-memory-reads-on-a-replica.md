---
status: accepted
---

# A Postgres memory can read from a replica

## Decision

`PostgresMemory` takes two Marten document stores. Its recall reads from the first. Its memorizing reads and commits
through the second.

- If you give it only one document store, both sides use that one, as before.
- The memory checks both stores against the id member that each identity names.

## Why

A reporting service reads far more than it writes. With a document store over a read replica, the reads of the recall no
longer load the primary.

## Consequences

- A branch reads from the primary. The recall is only as current as the replica, scopes included.
- The recall creates each missing mapped table on the primary
  ([ADR-0060](0060-a-point-read-on-postgres-sends-one-command.md)), and replication copies it to the replica.
- If an entity is only mapped on first use, its own first read creates its table. With a replica, both stores must map
  it in advance.
- If a replica doesn't have a new table yet, the first read of its entity fails until the replica catches up.
- A warp keeps the store it was made with. A commit asks its queries again, so make a warp with the primary's store.

## Rejected

- A replica's store with `AutoCreate.None`: if the primary lacked the table of an entity, the first read of it threw.
- Branches that read from the replica: a replica that lags shows an entity that a commit has already replaced. The
  commit answers `Stale`, and `RetryingCommit` commits again until the replica catches up.

## Measured

Postgres 16 in Docker on macOS, Release, 5 000 `Post` documents. We alternated three runs each of main (636d0286) and
this change. Other suites ran against the same server. The two stores use one database, so the numbers show what a
second store costs.

| A second | Before | After, one store | After, two stores |
| --- | --- | --- | --- |
| Point reads, one at a time | 3 241 – 3 809 | 3 475 – 4 078 | 3 524 – 3 981 |
| Point reads, 8 at once | 12 560 – 14 145 | 13 119 – 16 387 | 14 301 – 15 569 |
| Point reads, 64 at once | 17 233 – 18 073 | 17 931 – 18 585, once 7 897 | 17 533 – 18 468 |
| Commits of one post, one at a time | 1 924 – 1 948 | 1 637 – 2 018 | 1 925 – 2 001 |
| Commits of one post, 8 at once | 4 043 – 4 190 | 4 281 – 4 903 | 3 768 – 4 177 |

- We streamed the 5 000 posts twenty times. A stream took 9,1 – 9,3 ms with one store, and 13,4 – 15,2 ms with two.
- The first stream builds Marten's storage of `Post` in the store of the recall. After one stream to warm up, two stores
  took 10,3 ms, and one store 9,5 ms.
