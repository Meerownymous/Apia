---
status: accepted
---

# A memory counts the commits of each seldom written entity

## Decision

For each seldom written entity, a memory counts the commits that wrote it (`ICommitCounts`). The entity's store raises
the count in each commit that writes into it. `RememberingStore<T>` remembers all entities and returns them as long as
the count stays the same.

- You turn it on in the blueprint: `.SeldomWritten()`.
- Each read takes the count and the entities from the same state of the data (`ICountedReads`).
- Each commit of a bundle raises the count once ([ADR-0069](0069-postgres-commits-that-wait-together-write-as-one.md)).
  A Stale commit raises nothing.
- Postgres spreads each count over 64 rows of `apia_commit_counts`. A commit upserts a random one in its batch.

## Why

If nobody has written the entities since the last read, reading them again is wasted work.

## Consequences

- A Postgres commit sends one more command for each seldom written entity it writes.
- All memories over the same storage must agree on whether an entity is `.SeldomWritten()`.

## Rejected

- A count for every entity: Postgres saved 9 230 posts a second, compared to 9 778 without counts.
- Comparing a count inside the commit: any two commits of one entity refused each other.
- One row for each entity: two commits of one entity would wait for each other.
- Reading the count through the Marten session: Marten tries three times if the table is missing.
- Remembering entities while they stream: if a reader stops early, some would be missing.
- Remembering reads by id: slower on every backend.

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

### Remembered reads

Reads of 1 000 posts, Debug, three rounds, with a plain store and with a remembering store:

| Read | Backend | Plain | Remembering |
| --- | --- | --- | --- |
| one post by id | Postgres | 251–263 µs | 230–241 µs, straight from the store |
| all 1 000 posts | Ram | 0.14–0.25 ms | 0.14–0.15 ms |
| all 1 000 posts | File | 1.95–2.12 ms | 0.19–0.20 ms |
| all 1 000 posts | Postgres | 2.33–2.97 ms | 0.54–0.59 ms |
