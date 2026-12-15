---
status: accepted
---

# A memory scopes itself and takes its warps along

Amends [ADR-0037](0037-warps-stand-around-a-memory.md): the memory lays its own warps around what the scopes let
through.

## Decision

`IMemory` has a third member, `Scoped(scopes)`. It gives the memory within the scopes, and the warps of the memory
answer within them too.

```csharp
var scoped = memory.Scoped(scopes);
```

`WarpedMemory` hands its warps the scopes and scopes what it stands around. Every other memory scopes its recall and
its memorizing. `ScopedMemory` stays for a memory that is handed warps of its own.

## Why

A `ScopedMemory` asked for the warps again, and the memory inside held them already. An application named them in two
places. Every example handed `new EmptyWarps()`, so no warp ran within a scope.

A warp answers its own query and narrows by the scopes it is handed
([ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md)). So every warp of a memory holds within every scope,
and nothing is left to choose.

## Consequences

- A warp of a memory runs within its scopes. Before, it ran only where the scoped memory was handed it again.
- A memory scoped twice keeps both scopes.
- `MemoryEnvelope` takes a function that scopes. A wearer that states recall and memorizing alone is scoped around both.
- A memory built from a running branch, `new AsMemory(recall, new AsMemorizing(branch))`, holds no warps and gains none.
- The cost of `Scoped` on the three backends is not measured.

## Rejected

- **The warps as one object of the application, named twice.** The second naming stays.
- **A property of `IMemory` that gives its warps.** An interface declares no property, and the caller would compose
  what the memory can compose itself.
