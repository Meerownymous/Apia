---
status: accepted
---

# A Postgres memory is composed from a connection string

## Decision

`new PostgresMemory(connection, …)` builds the Marten document store itself, from the blueprints.

```csharp
new PostgresMemory(
    connection,
    "public",
    documents => new PostgresUserFeedWarp(documents).AsWarps(),
    new EntityBlueprint<Post>(post => post.PostId),
    new EntityBlueprint<User>(user => user.UserId)
);
```

- The member that an identity names becomes Marten's document id. Indexes come from the blueprint
  ([ADR-0043](0043-an-index-stands-in-the-blueprint-beside-the-id.md)).
- Warps get the Marten store, and read through a pool of their own
  ([ADR-0067](0067-a-postgres-connection-goes-back-unreset.md)). Added stores come after them.
- Tables are named as in [ADR-0076](0076-an-entity-is-stored-under-its-full-name.md).

If the connection string sets no value, the pool is 20 and `Max Auto Prepare` is 32. The commit turn is as wide as the
pool. `PostgresCommit` creates its tables before it takes its connection.

## Why

Otherwise you declare every id twice, in the identity and in Marten's mapping, and tune pool and turn by hand. Commits
that wait for a new table used up every connection.

## Consequences

- An identity that computes its id names no member. This memory refuses it with `InvalidOperationException`. Ram and
  File save it.
- A query that reads while it streams needs two connections. The default pool handles 16 of them.
- If your pooler doesn't support prepared statements, set `Max Auto Prepare=0`.
- With your own Marten store, you set the mapping, the pool and the turn
  ([ADR-0017](0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md)).

## Rejected

- A hand-written identity with Marten's convention: they can silently disagree.
- Npgsql's own pool of 100: one process uses up a stock server.
- A turn one narrower than the pool: a read can take the spare connection.

## Measured

Postgres 16 in Docker on macOS, `max_connections` 100, Release, turn as wide as the pool. Units a second, median of
three runs (pool 5: one run, pool 30: the mean of two).

| Pool | 5 | 10 | 20 | 30 | 40 |
| --- | --- | --- | --- | --- | --- |
| Saves, 64 at once | 4 817 | 6 655 | 8 370 | 8 799 | 8 789 |
| Read, then commit, 64 at once | 3 290 | 4 536 | 5 519 | 5 271 | 4 876 |
| Read, then commit on 8 posts, 64 at once | 3 354 | 4 476 | 5 011 | 4 676 | 4 129 |
| Point reads, 64 at once | 12 399 | 17 503 | 22 746 | 24 016 | 24 430 |
| Point reads, 8 at once during 64 commits | 5 619 | 5 735 | 4 965 | 4 154 | 3 492 |

- 64 first commits at once: 5 failed at pool 2, 40 at pool 20 and 40. If the tables are created first, all commit at
  every width from 2 to 40.
- 32 queries that read while they stream: 21 timed out at pool 20. With pool 40, all of them finish.
- `Matching` on the author over 50 000 posts of 5 000 authors: 0,34 ms with an index, 11,5 ms without.

### Your own Marten store

The memory checks its id members against the blueprint.

Release, macOS, Postgres 16 in Docker. The memory uses a document store that maps `Post` to `PostId`. 400 commits of one
post each and 800 reads of one post by id. Medians after the first 50, in milliseconds, three memories each.

| | commit | read |
|---|---:|---:|
| without the check | 0,67–0,71 | 0,27–0,28 |
| with the check | 0,62–0,70 | 0,25–0,28 |
