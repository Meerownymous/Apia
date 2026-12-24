---
status: accepted
---

# Warps stand around a memory

Amended by [ADR-0051](0051-a-memory-scopes-itself-and-takes-its-warps-along.md): a memory scopes itself, and its warps
answer within the scopes.

## Decision

`WarpedMemory` is a memory whose recall and branches answer a query through the warps. Every backend lays it around
what it composed, features included, through the `ImprintedMemory` all of them share. A composition gives its warps to
the backend's memory, as before: `new RamMemory(warps, …)`.

## Why

The warps travelled through branches, blobs, blueprints and features: fourteen declarations handed them on. Below the
outermost memory they answered nothing. A blob memory and a scoped memory read only the entities of the memory inside.

## Consequences

- `AsRecall` answers every query by the query itself. `IFeature`, `IBlueprint`, the blobs and the branches over stores
  take no warps.
- `WarpedMemory` hands a query on to the memory inside together with its warp
  ([ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md)).
- A `ScopedMemory` takes warps of its own and lays a `WarpedMemory` around what its scopes let through. `ScopedWarps`
  holds those warps to the scopes.
- `WarpedMemory` alone decides whether a warp or the query answers.
- A `WarpedMemory` around a scoped memory reads past the scopes.

## Rejected

- A composition lays `WarpedMemory` around its memory itself: everyone chooses the order of the two, and one order
  leaks.
