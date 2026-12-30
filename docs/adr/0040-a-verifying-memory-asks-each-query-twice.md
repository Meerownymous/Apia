---
status: accepted
---

# A verifying memory asks each query twice

## Decision

A `DeterminismVerifyingMemory` wraps a memory and asks each query twice. It compares the answers as a commit does
([ADR-0038](0038-a-decision-rests-on-the-revisions-of-its-entities.md)). If they differ, it throws an
`InvalidOperationException` that names the query. The test fixtures put it around the memories of every backend.

```csharp
new DeterminismVerifyingMemory(new RamMemory(new ShopBlueprint()));
```

## Why

A query that reads a clock gives a different answer each time, so commits become stale although nobody wrote anything. A
commit only asks again after a revision moved, so a test with one process never shows it.

## Consequences

- Answers may differ if the verifying memory writes in the meantime.
- `Entity`, `All` and `Matching` are asked once.
- A write past the verifying memory isn't counted. If a query reads that write only the second time, the memory throws.

## Rejected

- Ram asks every query twice: every read of a memory in production costs double.
- Ram asks only the first query of each kind twice: it misses a later difference.
- Checking at the commit: in a quiet process, no revision moves.
- A blueprint adds the check: it only reaches blueprints that the test passes in.
- One turn for both asks: if the branch of a query commits meanwhile, the query waits forever.
- Replaying the reads of the first ask: a different read order breaks it.
- A third ask after a difference: a query that flips between two answers passes.

## Measured

Release, milliseconds per call, without → with the verifying memory, one run.

| Call | Ram, 1 000 posts | Ram, 50 000 posts | File, 1 000 posts | Postgres, 1 000 posts |
| --- | --- | --- | --- | --- |
| Projection through the recall | 0.19 → 0.35 | 3.8 → 4.0 | 1.9 → 3.9 | 3.6 → 4.6 |
| Aggregate through the recall | 0.23 → 0.54 | 2.8 → 6.7 | 1.9 → 7.0 | 3.7 → 6.4 |
| A branch asking and committing | 0.37 → 0.74 | 5.6 → 10.5 | 2.3 → 4.5 | 4.7 → 5.0 |
