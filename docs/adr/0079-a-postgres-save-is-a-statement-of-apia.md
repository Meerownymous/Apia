---
status: accepted
---

# A Postgres save is a statement of Apia

## Decision

`DirectUpsertOperation` saves entities with `insert … on conflict do update`. It fills each column from the entity.
Marten's upsert function saves only where `IsUpsertedDirectly` does not hold, for example:

- Marten compares a version or a revision,
- a time, an enum or a collection has a column of its own,
- the table has further columns of Marten, such as headers.

Marten also saves where the session has a listener. A plain bulk save passes by the listener, as before.

This amends [ADR-0021](0021-a-postgres-store-streams-and-saves-many-entities-at-once.md),
[ADR-0030](0030-a-bulk-save-reads-each-row-back-by-index.md) and
[ADR-0057](0057-a-postgres-commit-goes-out-with-its-batch.md).

## Why

Marten's function reads each row back. Postgres takes that read for a conflict and refuses commits that save entities of
their own.

## Consequences

- Apia names the columns that Marten fills. A new version of Marten may add one: the tests named `AsMartenWrites`
  compare the rows.
- A bulk save no longer asks `pg_proc`, and takes tenants and hierarchies too. A failed one keeps its connection's
  prepared statements.
- Marten sorts a batch over foreign keys, deletions first. A commit that moves 64 entities off a removed one now fails, as
  a smaller one did.

## Rejected

- The statement for soft deleted entities alone: eight writers would save every other entity at half the pace.

## Measured

Commits a second on Postgres 16, Release, pool of 12, 10 000 posts, median of three runs of 1.2 seconds.

| Commit | Writers | Before | After | Soft deleted, before | After |
| --- | --- | --- | --- | --- | --- |
| Save one new | 1 | 2 565 | 2 540 | 3 005 | 2 951 |
| | 8 | 4 409 | 10 176 | 5 155 | 10 567 |
| | 64 | 4 630 | 11 182 | 5 056 | 11 466 |
| Read, save one | 1 | 1 649 | 1 637 | 1 658 | 1 636 |
| | 8 | 3 934 | 3 915 | 3 918 | 3 984 |
| | 64 | 5 445 | 5 289 | 5 418 | 5 212 |
| Save 1 000 | 1 | 99 | 157 | 88 | 142 |
