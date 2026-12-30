---
status: accepted
---

# Postgres commits that wait at the same time are written together

## Decision

If several commits wait at the same time, a Postgres memory writes them in one serializable transaction, a bundle. If no
bundle is running, a commit starts one at once, so a lone writer never waits. A second and third bundle start once three
commits wait. The commits in a bundle are its members.

A commit is written alone if:

- an added store keeps one of its entities,
- it saves or removes more than 64 entities,
- it reads or writes an entity that an earlier member writes.

If Postgres refuses a bundle, or it is Stale, each member is written alone, with its own outcome. If a bundle loses its
connection, it may already be stored, so each member throws.

This amends [ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md): before, each commit had its own transaction.

## Why

Each commit costs Postgres a transaction, a revision and a round trip. Eight writers only reached 81 % of EF Core's
saves.

## Consequences

- `BundlingCommitTests` checks each case on the real database, and fails without the rule.
- If a read has moved, the bundle costs one round trip, and every member needs a second transaction.
- A lone writer goes through the queue too: 3 % fewer decisions that count before they save.
- `BundlingCommit` is public. One constructor takes how many bundles run at once.

## Rejected

- One bundle at a time: four members per bundle, and 7 % fewer saves than without bundles.
- A new bundle whenever another one is running: nearly every commit was written alone.

## Measured

Postgres, Release, macOS, 50 000 posts, rounds 3 to 5 of 2 s, before (99f16446) and after. Operations a second:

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

At 5 million posts, in four runs, saves reach 85 to 100 % of EF Core, and changes 84 to 97 %.
