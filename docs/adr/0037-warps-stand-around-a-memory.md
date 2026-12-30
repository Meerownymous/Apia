---
status: accepted
---

# Warps are wrapped around a memory

Amended by [ADR-0051](0051-a-memory-scopes-itself-and-takes-its-warps-along.md): a memory scopes itself, and its warps
answer within the scopes.

## Decision

`WarpedMemory` is a memory whose recall and branches answer a query through the warps. Every backend wraps it around
what it composed, features included. All backends do this through the same `ImprintedMemory`. You still give your warps
to the backend's memory: `new RamMemory(warps, …)`.

## Why

The warps were passed through branches, blobs, blueprints and features, in fourteen declarations. Only the outermost
memory ever used them. A blob memory and a scoped memory only read the entities of the memory inside.

## Consequences

- `AsRecall` lets every query answer itself. `IFeature`, `IBlueprint`, the blobs and the branches over stores take no
  warps.
- `WarpedMemory` passes a query to the memory inside, together with its warp
  ([ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md)).
- A `ScopedMemory` takes its own warps and wraps a `WarpedMemory` around what its scopes let through. `ScopedWarps`
  keeps those warps within the scopes.
- Only `WarpedMemory` decides whether a warp or the query answers.
- A `WarpedMemory` around a scoped memory reads past the scopes.

## Rejected

- You wrap `WarpedMemory` around your memory yourself: everyone would choose the order of the two, and one order leaks.
