---
status: superseded by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md)
---

# Scopes hold for warps

Superseded by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md).

## Decision

A scope holds for warps. This replaces ADR-0001, deleted in #53.

- The results of an aggregate warp pass through the scope's inclusion rule.
- The warp gets the scope's condition on its results. A warp that limits its read narrows by that condition first.
- An aggregate warp answers behind a scope only where the scope of its results has a condition. Elsewhere the query
  answers.
- Where a warp reads a scoped entity other than its results, the query answers by itself. So does a projection
  whose warp reads a scoped entity.
- `AnswerVerifyingWarps` compares a warp's answer with the query's own.
- A warp says whether it bypasses the scopes ([ADR-0018](0018-a-warp-says-which-scopes-it-bypasses.md)).

## Why

A leaking warp breaks [ADR-0005](0005-every-backend-behaves-the-same.md).
A warp that limits first gives fewer results than the query.

## Consequences

- A scoped memory is a complete boundary.
- A memory has one scoped memory with every rule. Two rules on one entity are one scope
  with both values ([ADR-0036](0036-a-scope-carries-what-it-decides-by.md)).
- A scoped memory over another holds warps to its own scopes.

## Rejected

- Warps bypass scopes (ADR-0001): silent leaks and differing answers.
- The warp applies the scope's expression on trust: the boundary rests on discipline.
