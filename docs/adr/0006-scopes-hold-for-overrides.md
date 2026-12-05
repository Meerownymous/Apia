---
status: accepted
---

# Scopes hold for overrides, and queries name the types they read

[ADR-0018](0018-a-query-is-observed-and-a-warp-names-its-types.md) replaces the naming of read types: a
memory records what a query opens, and a warp, as an override is now called, names its types.

A scope holds for overrides, replacing ADR-0001:

- An aggregate override's results pass through the scope's inclusion rule. The override is offered the scope's condition as an optimisation, through the `IConditions` it is handed.
- An aggregate whose override names a scoped type other than the type of its results answers through its own implementation inside that scope, since the scope tests the entities of a type one by one.
- A projection whose read types include a scoped type answers through its own implementation inside that scope, since the scope tests entities and a projection computes a value.

Every query names the entity types it reads. A query answering itself sees only those types; reading another fails, naming the query and the type, so RAM tests catch it. The declared types also give [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md) its fast path and lock set.

## Why

A leaking override breaks behavioural equivalence (ADR-0005) and the seam promise, and a forgotten filter is a silent data leak.

## Considered Options

- Overrides bypass scopes (ADR-0001) — silent leaks, and answers differ with and without the override.
- Pass the scope as an expression the override applies — discipline wearing a type.
- Queries declare their read types — adopted: enforcement makes it a checked fact.

## Consequences

- Every query gains a member.
- A scoped memory is a complete boundary and documented as one.
- ADR-0001 is deleted (#53).
