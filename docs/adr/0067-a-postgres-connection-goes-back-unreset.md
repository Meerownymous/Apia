---
status: accepted
---

# A Postgres connection goes back to the pool without a reset

## Decision

A Postgres memory composed from a connection string returns its connections to the pool without a reset, as with
`No Reset On Close=true`. If the connection string sets this itself, its value stays.

If an added store takes part in a commit, the commit resets its connection after its transaction, with Npgsql's
commands. Warps read through their own Marten store, whose pool resets its connections.

This amends [ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md), which rejected connections without a reset.

## Why

Npgsql's reset cost every commit seven commands. Apia's own settings use `set local`, so they end with the transaction.

ADR-0057 objected that added stores and warps run their own statements. That is solved: a commit resets what an added
store leaves behind, and the pool of the warps resets what a warp leaves behind.

## Consequences

- `PostgresCommitTests` checks that no setting of an added store or a warp reaches the next user of a connection.
- It also checks that a failed commit leaves no lock of an added store behind.
- If you give the memory a Marten store, the reset stays as your connection string sets it.
- The pool of the commits and the turn keep their size
  ([ADR-0017](0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md)). The warps can use up to the same number
  of connections in addition.

## Rejected

- The reset commands in the batch of every commit: 3 % fewer saves than without a reset. Npgsql's own reset cost 7 %.

## Measured

Postgres, Release, macOS, 50 000 posts, eight writers, rounds 3 to 5 of 2 s, two runs. Operations a second:

| Postgres | Reset | Unreset |
| --- | --- | --- |
| Commits of one new post | 8 082–8 205 | 8 689–8 736 |
| Read a post, change it, commit | 5 067–5 151 | 5 554–5 669 |
| Count the posts of an author, then save one | 657–702 | 721–746 |
