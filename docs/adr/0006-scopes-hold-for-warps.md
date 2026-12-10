---
status: accepted
---

# Scopes hold for warps

A scope holds for warps, replacing ADR-0001:

- An aggregate warp's results pass through the scope's inclusion rule. The warp is handed the scope's condition on the type of its results, the one type it answers for behind a scope, and a warp that limits its read narrows by that condition before the limit.
- An aggregate warp answers behind a scope only where the scope of its result type states a condition; behind a scope that states none, the query answers itself. `AnswerVerifyingWarps` holds a warp's answer, as far as the condition lets it through, to the query's own.
- An aggregate whose warp names a scoped type other than the type of its results answers through its own implementation inside that scope, since the scope tests the entities of a type one by one.
- A projection whose warp names a scoped type answers through its own implementation inside that scope, since the scope tests entities and a projection computes a value.

A warp names the types its own statement reads, and a memory records the types a query opens while it answers ([ADR-0018](0018-a-query-is-observed-and-a-warp-names-its-types.md)). The decisions above read the warp's names.

## Why

A leaking warp breaks behavioural equivalence (ADR-0005) and the seam promise, and a forgotten filter is a silent data leak. A warp that takes its limit and leaves the narrowing to the scope answers with fewer than the query, so the condition binds every warp that limits its read.

## Considered Options

- Warps bypass scopes (ADR-0001) — silent leaks, and answers differ with and without the warp.
- Pass the scope as an expression the warp applies, and trust it — discipline wearing a type.
- The scope filters a warp's results and tests the types it names — adopted: the boundary holds whatever the warp does with the condition, and `AnswerVerifyingWarps` catches a warp whose limit comes first.

## Consequences

- A warp that limits its read narrows by the condition first.
- A scoped memory is a complete boundary and documented as one.
- A memory has one scoped memory holding every rule. Two rules on one type, such as tenant and author, are one scope carrying both values ([ADR-0036](0036-a-scope-carries-what-it-decides-by.md)). A scoped memory over another holds warps to its own scopes alone, since it reaches the inner one only through its entities.
- ADR-0001 is deleted (#53).
