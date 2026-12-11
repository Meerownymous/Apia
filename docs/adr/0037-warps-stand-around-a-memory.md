---
status: accepted
---

# Warps stand around a memory

`WarpedMemory` is a memory whose recall and branches answer a query through the warps. Every backend lays it around
what it composed, features included, through the `ImprintedMemory` all of them share. It hands a query on to the memory
inside together with its warp ([ADR-0039](0039-a-query-its-warp-answers-is-a-question-too.md)). A composition hands its warps to the backend's memory, as before:
`new RamMemory(warps, …)`.

## Why

The warps travelled through branches, blobs, blueprints and features, fourteen types that hand them on. Below the
outermost memory they answered nothing, since a blob memory and a scoped memory read only the entities of the memory
inside.

## Consequences

- `AsRecall` answers every query by the query itself. `IFeature`, `IBlueprint`, the blob types and the branches over
  stores take no warps.
- A `ScopedMemory` takes warps of its own and lays a `WarpedMemory` around what its scopes let through, the warps held
  to those scopes by `ScopedWarps` ([ADR-0006](0006-scopes-hold-for-warps.md)). Whether a warp or the query answers is
  decided in `WarpedMemory` alone. A `WarpedMemory` around a scoped memory reads past the scopes.

## Considered Options

- The warps leave the constructors of the backends, and a composition lays `WarpedMemory` around its memory —
  everyone then chooses the order of the two, and one of the two orders leaks.
