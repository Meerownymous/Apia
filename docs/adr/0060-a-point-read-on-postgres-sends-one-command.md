---
status: accepted
---

# A point read on Postgres sends one command

## Decision

A point read of a Postgres memory sends one command. This is true from the first read on.

- At the first read and at the first commit, Marten creates the missing tables of all documents its store maps.
- A memory uses one session to read Marten's tables by id, and opens a new session for every other read. A branch reads
  in the same way.

## Why

If the first read of an entity also creates its table, it takes three round trips.

One session for each branch saves nothing: Marten takes a pooled connection for each command and returns it.

## Consequences

- A memory composed from a connection string maps an entity when it is first asked about it, and creates its table then.
- The session lives as long as the memory. With `UseStickyConnectionLifetimes`, a store gives it one connection, and
  parallel reads on it fail.
- A write only creates its own table. Creating every table inside the transaction made `RacingCommitTests` take 3 min
  45 s. Now they take 50 s.
- At the first stream of an entity, Marten adds an unguarded table of versions to a session, so streams share no
  session.
- The stores that a branch reads from refuse `Write`.

## Rejected

- A read that treats a missing table as empty: Marten repeats a failed command three times. So the read sent four
  commands and took 385 ms.
- One session for each branch: it is just as fast and takes four more classes.

## Measured

Postgres 16 in Docker on macOS, Release, 5 000 `Post` documents, 4 000 reads by id after 400 to warm up. We alternated
three runs each of main (636d0286) and this change, while other suites ran against the same server.

| A second | Before | After |
| --- | --- | --- |
| Point reads, one at a time | 3 241 – 3 809 | 3 475 – 4 078 |
| Point reads, 8 at once | 12 560 – 14 145 | 13 119 – 16 387 |
| Point reads, 64 at once | 17 233 – 18 073 | 17 931 – 18 585, once 7 897 |
| Commits of one post, one at a time | 1 924 – 1 948 | 1 637 – 2 018 |
| Commits of one post, 8 at once | 4 043 – 4 190 | 4 281 – 4 903 |

- A stream of the 5 000 posts took 9,8 – 11,2 ms before and 9,1 – 9,3 ms after.
- These are medians of twenty fresh memories on b418d1c. The first read took 27,2 ms before and 27,8 – 30,4 ms after.
  The second read took 0,56 ms before and 0,57 – 0,64 ms after.

### One session for each branch

Postgres 16 in Docker on macOS, Release, both compositions in one process, milliseconds per operation.

| Operation | One session per branch | One session per read |
| --- | --- | --- |
| Branch reading 50 by id | 19,55 | 19,78 |
| Read 5, save 1, commit | 3,13 | 3,16 |
| The same, 64 at once | 0,581 | 0,584 |
| Save 1, commit | 1,11 | 1,11 |
| Replace a blob, commit | 2,87 | 2,84 |
| Read 1, save 1, commit, 64 at once on one post | 0,656 | 0,679 |

A session costs 1 µs, and a read takes 390 µs. A read allocates 1,2 KB more.
