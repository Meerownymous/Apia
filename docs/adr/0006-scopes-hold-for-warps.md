---
status: superseded by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md)
---

# Scopes also apply to warps

Superseded by [ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md).

## Decision

A scope also applies to warps. This replaces ADR-0001, deleted in #53.

- The results of an aggregate warp are filtered by the scope's inclusion rule.
- The warp gets the scope's condition on its results. If a warp limits its read, it applies that condition first.
- Behind a scope, an aggregate warp only answers if the scope of its results has a condition. Otherwise the query
  answers.
- If a warp reads a scoped entity that isn't its result, the query answers by itself. The same is true for a projection
  whose warp reads any scoped entity.
- `AnswerVerifyingWarps` compares a warp's answer with the query's own.
- A warp says whether it bypasses the scopes ([ADR-0018](0018-a-warp-says-which-scopes-it-bypasses.md)).

## Why

If a warp leaks entities, it breaks [ADR-0005](0005-every-backend-behaves-the-same.md). If a warp limits before it
filters, it returns fewer results than the query.

## Consequences

- A scoped memory never leaks an entity, through a warp either.
- A memory has one scoped memory with every rule. Two rules on one entity become one scope with both values
  ([ADR-0036](0036-a-scope-carries-what-it-decides-by.md)).
- If you scope a memory that is already scoped, the new one applies its own scopes to warps.

## Rejected

- Warps bypass scopes (ADR-0001): entities leak without an error, and answers differ.
- We trust the warp to apply the scope's expression: the boundary would depend on discipline.
