---
status: accepted
---

# A store remembers its answers until the commit count changes

## Decision

`RememberingStore<T>` remembers the result of reading all entities. It returns that result again as long as the commit
count stays the same ([ADR-0071](0071-a-commit-counts-the-commits-of-each-entity.md)). If the count has changed, it
forgets everything and asks the inner store.

- Each read takes the count and the entities from the same state of the data (`ICountedReads`). On Postgres this is one
  transaction.
- A read is only remembered once it is complete.
- `Entity`, `Versions`, `Matching` and `Write` go to the inner store. A write that changes an entity raises the count.
- You turn it on in the blueprint of an entity: `new EntityBlueprint<Post>(post => post.PostId).SeldomWritten()`.

## Why

If nobody has written the entities since the last read, reading them again is wasted work.

## Consequences

- Reading all entities gets faster on File and Postgres, because it only reads one count.
- A memory remembers for as long as it lives.
- Every memory over the same storage must give the entity `.SeldomWritten()`. A memory without it writes without raising
  the count.
- Even if replicas lag differently, the count and its entity come from one replica.

## Rejected

- Passing decorators to the memory: readers would have to learn a second way to shape an entity.
- Remembering an answer without a count: a commit of another memory would go unnoticed.
- Remembering all entities while they stream: if a reader stops early, some entities would be missing.
- Remembering reads by id: slower on every backend, and twice as slow on Postgres because of the transaction.

## Measured

Reads of 1 000 posts, Debug, three rounds, with a plain store and with a remembering store:

| Read | Backend | Plain | Remembering |
| --- | --- | --- | --- |
| one post by id | Postgres | 251–263 µs | 230–241 µs, straight from the store |
| all 1 000 posts | Ram | 0.14–0.25 ms | 0.14–0.15 ms |
| all 1 000 posts | File | 1.95–2.12 ms | 0.19–0.20 ms |
| all 1 000 posts | Postgres | 2.33–2.97 ms | 0.54–0.59 ms |
