---
status: accepted
---

# A verifying memory asks each query twice

## Decision

A `DeterminismVerifyingMemory` stands around a memory and asks each query twice. It compares the answers as a commit
does ([ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md)). Where they differ, it throws an
`InvalidOperationException` naming the query. The fixtures of the tests put it around the memories of every backend.

```csharp
new DeterminismVerifyingMemory(
    new RamMemory(
        new ShopBlueprint()
    )
);
```

## Why

A query that reads a clock answers differently each time and sends commits stale for no write. A commit asks again only
after a revision moved, so a test of one process never shows it.

## Consequences

- Answers that differ beside a write of the verifying memory pass.
- `Entity`, `All` and `Matching` are asked once.
- A write past the verifying memory is uncounted: a query that reads it between its asks throws.

## Rejected

- Ram asks every query twice: every read of a memory in use doubles.
- Ram asks the first query of each kind twice: a later difference passes.
- The check at the commit: a quiet process moves no revision.
- A blueprint imprints the check: it reaches only blueprints the test hands in.
- One turn over both asks: a query whose branch commits meanwhile waits forever.
- The first ask's reads replayed: another read order diverges.
- A third ask on a difference: a query flipping between two answers passes.

## Measured

Release, milliseconds a call, without → with the verifying memory, one run.

| Call | Ram, 1 000 posts | Ram, 50 000 posts | File, 1 000 posts | Postgres, 1 000 posts |
| --- | --- | --- | --- | --- |
| Projection through the recall | 0.19 → 0.35 | 3.8 → 4.0 | 1.9 → 3.9 | 3.6 → 4.6 |
| Aggregate through the recall | 0.23 → 0.54 | 2.8 → 6.7 | 1.9 → 7.0 | 3.7 → 6.4 |
| A branch asking and committing | 0.37 → 0.74 | 5.6 → 10.5 | 2.3 → 4.5 | 4.7 → 5.0 |
