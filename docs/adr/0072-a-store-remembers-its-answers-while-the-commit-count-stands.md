---
status: accepted
---

# A store remembers its answers while the commit count stands

## Decision

`RememberingStore<T>` answers a read of all entities again with what it answered before. It does so while the
commit count of its entity stands ([ADR-0071](0071-a-commit-counts-the-commits-of-each-entity.md)). Where
the count moved, it forgets all and asks the inner store.

- Each read takes the count and the entities from one state of the data (`ICountedReads`), on Postgres one
  transaction.
- A read is remembered once read to its end.
- `Entity`, `Versions`, `Matching` and `Write` go to the inner store. A write that changes an entity raises the count.
- An entity takes it with its blueprint: `new EntityBlueprint<Post>(post => post.PostId).SeldomWritten()`.

## Why

We do not want to read the same entities from storage again if nobody has written them since.

## Consequences

- A read of all entities gains on File and Postgres: one count stands in for the stream.
- What a memory remembers lives as long as it does.
- Every memory over one storage gives the entity `.SeldomWritten()`. One without it writes uncounted.
- Behind replicas that lag apart, the count and its entity come from one replica.

## Rejected

- Decorators handed to the memory beside the blueprints: a reader learns a second way to shape an entity.
- A remembered answer without a count: a commit of another memory would stay unseen.
- A read of all entities that remembers while it streams: a reader that stops early would leave half the entities.
- A read by id that remembers: it was slower on every backend, and twice as slow on Postgres, for the transaction.

## Measured

Reads of 1 000 posts, Debug, three rounds, plain and through a remembering store:

| Read | Backend | Plain | Remembering |
| --- | --- | --- | --- |
| one post by id | Postgres | 251–263 µs | 230–241 µs, straight from the store |
| all 1 000 posts | Ram | 0.14–0.25 ms | 0.14–0.15 ms |
| all 1 000 posts | File | 1.95–2.12 ms | 0.19–0.20 ms |
| all 1 000 posts | Postgres | 2.33–2.97 ms | 0.54–0.59 ms |
