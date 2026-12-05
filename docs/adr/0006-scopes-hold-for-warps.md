---
status: accepted
---

# Scopes hold for warps, and queries name the types they read

[ADR-0018](0018-a-query-is-observed-and-a-warp-names-its-types.md) replaces the naming of read types: a
memory records what a query opens, and a warp names its types.

A scope holds for warps, replacing ADR-0001:

- An aggregate warp's results pass through the scope's inclusion rule. The warp is offered the scope's condition as an optimisation, through the `IConditions` it is handed.
- An aggregate whose warp names a scoped type other than the type of its results answers through its own implementation inside that scope, since the scope tests the entities of a type one by one.
- A projection whose warp names a scoped type answers through its own implementation inside that scope, since the scope tests entities and a projection computes a value.

Every query names the entity types it reads. A query answering itself sees only those types; reading another fails, naming the query and the type, so RAM tests catch it. The declared types also give [ADR-0004](0004-commit-protects-query-decisions-by-answer-comparison.md) its fast path and lock set.

## Why

A leaking warp breaks behavioural equivalence (ADR-0005) and the seam promise, and a forgotten filter is a silent data leak.

## Considered Options

- Warps bypass scopes (ADR-0001) — silent leaks, and answers differ with and without the warp.
- Pass the scope as an expression the warp applies — discipline wearing a type.
- Queries declare their read types — adopted: enforcement makes it a checked fact.

## Consequences

- Every query gains a member.
- A scoped memory is a complete boundary and documented as one.
- A memory has one scoped memory holding every rule. Two rules on one type, such as tenant and author, are one scope over a filter carrying both values. A scoped memory over another holds warps to its own scopes alone, since it reaches the inner one only through its vaults.
- ADR-0001 is deleted (#53).
