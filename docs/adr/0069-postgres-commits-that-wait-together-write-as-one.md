---
status: accepted
---

# Postgres commits that wait together write as one

## Decision

A Postgres memory writes the commits that wait at the same time in one serializable transaction, a bundle. A commit
that finds no bundle under way starts one at once, so a lone writer waits for nobody. A second and a third bundle start
once three commits wait. The commits of a bundle are its members.

A commit writes alone where:

- an added store keeps one of its entities,
- it saves or removes more than 64 entities,
- it reads or writes an entity that an earlier member writes.

A bundle that Postgres refuses, or that answers Stale, writes each member alone, so each answers as it would alone. A
bundle that loses its connection may be stored already, so each member throws.

This amends [ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md): a commit went out in a transaction of its
own.

## Why

A commit costs Postgres a transaction, a revision and a round trip. Eight writers saved 81 % of what EF Core saves.

## Consequences

- `BundlingCommitTests` holds each case on the real database, and fails without the rule it holds.
- A moved read costs the bundle a round trip, and every member a second transaction.
- A lone writer passes the queue: 3 % fewer decisions that count before they save.
- `BundlingCommit` is public, with a constructor that takes how many bundles run at once.

## Rejected

- One bundle at a time: four members a bundle, and 7 % fewer saves than none.
- A bundle beside each one under way: nearly every commit went alone.

## Measured

Postgres, Release, macOS, 50 000 posts, rounds 3 to 5 of 2 s, before (99f16446) and after. A second:

| Postgres | 1 writer | 8 writers | 64 writers |
| --- | --- | --- | --- |
| Commits of one new post | 2 709–2 845, 2 848–2 863 | 8 641–8 671, 10 266–10 326 | 10 305–10 618, 15 307–15 553 |
| Read a post, change it, commit | 1 534–1 554, 1 516–1 541 | 5 556–5 585, 5 647–5 711 | 6 173–6 437, 9 552–9 752 |
| Count the posts of an author, then save one | 918–931, 892–904 | 694–740, 731–747 | 651–660, 686–692 |

The comparison program, eight writers, median of five rounds, EF Core in the same run:

| 50 000 posts | Before | After | EF Core |
| --- | --- | --- | --- |
| Save a new post | 7 843 | 9 583 | 9 491 |
| Change a post | 5 345 | 5 484 | 5 843 |

At 5 million posts, four runs: saves reach 85 to 100 % of EF Core, changes 84 to 97 %.
