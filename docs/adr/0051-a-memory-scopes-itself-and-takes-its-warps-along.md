---
status: accepted
---

# A memory scopes itself and takes its warps along

Amends [ADR-0037](0037-warps-stand-around-a-memory.md): the memory lays its own warps around what the scopes let
through.

Amended by [ADR-0059](0059-a-scoped-recall-gives-its-scopes-to-the-warps-beneath.md): the warps beneath a
scoped recall get its scopes.

## Decision

`IMemory` has a third member, `Scoped(scopes)`. It gives the memory within the scopes, and the warps of the memory
answer within them too.

```csharp
var scoped = memory.Scoped(scopes);
```

`WarpedMemory` hands its warps the scopes and scopes what it stands around. Every other memory scopes its recall and
memorizing. `ScopedMemory` stays for a memory that is handed warps of its own.

## Why

A `ScopedMemory` asked for the warps again, and the memory inside held them already. An application named them in two
places. Every example handed `new EmptyWarps()`, so no warp ran within a scope.

A warp answers its own query and narrows by the scopes it is handed
([ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md)). So every warp of a memory holds within every scope,
and no choice is left.

## Consequences

- A warp of a memory runs within its scopes. Before, it ran only where the scoped memory was handed it again.
- A memory scoped twice keeps both scopes.
- `MemoryEnvelope` takes a function that scopes. One that states recall and memorizing alone is scoped around both.
- A memory built from a running branch, `new AsMemory(recall, new AsMemorizing(branch))`, answers through the warps
  beneath its recall within its scopes.

## Rejected

- **The warps as one object of the application, named twice.** The second naming stays.
- **A property of `IMemory` that gives its warps.** An interface declares no property, and the caller would compose
  what the memory can compose itself.

## Measured

A second, 50 000 posts, eight at work at once, Release, Postgres 16 in Docker on macOS, one run:

| | RAM | File | Postgres |
| --- | --- | --- | --- |
| Point reads | 401 597 | 22 883 | 10 919 |
| Point reads within a scope | 560 986 | 23 169 | 10 459 |
| Commits of one post | 74 070 | 230 | 2 617 |
| Commits of one post within a scope | 50 517 | 217 | 1 962 |
| A count through its warp | | | 3 669 |
| A count through its warp within a scope | | | 3 940 |

The scoped commits ran after the others, on a memory that held more posts.
