---
status: accepted
---

# A store remembers its answers while the commit count stands

## Decision

`RememberingStore<T>` answers a read by id and a read of all entities again with what it answered before. It does so
while the commit count of its entity stands ([ADR-0064](0064-a-commit-counts-the-commits-of-each-entity.md)). Where
the count moved, it forgets everything and asks the inner store.

- Each read asks the count first, so an answer is never older than its count.
- A read of all entities is remembered once it was read to its end.
- `Versions`, `Matching` and `Write` go to the inner store.
- An entity takes it with its blueprint: `new EntityBlueprint<Post>(post => post.PostId, new SeldomWrittenFeature())`.

## Why

A memory that serves the same entities again and again reads them once.

## Consequences

- A read of all entities gains on File and Postgres: one count stands in for the stream.
- A read by id gains nothing measurable: the count costs about as much as the read.
- A branch compares every read by id at commit, so a remembered answer that a commit overtook still turns it Stale.
- What a memory remembers lives as long as the memory.
- Behind a pool of replicas, a count may run ahead of its entity, which then stays remembered until the next
  commit.

## Rejected

- Decorators handed to the memory beside the blueprints: a reader learns a second way to shape an entity.

- A remembered answer without a count: a commit of another memory would stay unseen.
- A read of all entities that remembers while it streams: a reader that stops early would leave half the entities.

## Measured

Reads of 1 000 posts, Debug, the medians of two runs, plain and through a remembering store:

| Read | Backend | Plain | Remembering |
| --- | --- | --- | --- |
| one post by id | Ram | 0.7 µs | 1.1–1.2 µs |
| one post by id | File | 32.7 µs | 32.9–33.0 µs |
| one post by id | Postgres | 255–268 µs | 242–245 µs |
| all 1 000 posts | Ram | 0.146 ms | 0.141–0.144 ms |
| all 1 000 posts | File | 1.80–1.83 ms | 0.17 ms |
| all 1 000 posts | Postgres | 3.4–3.6 ms | 0.40–0.56 ms |
