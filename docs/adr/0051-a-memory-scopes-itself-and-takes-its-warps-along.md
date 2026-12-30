---
status: accepted
---

# A memory scopes itself and its warps

Amends [ADR-0037](0037-warps-stand-around-a-memory.md): the memory puts its own warps around what the scopes let
through.

Amended by [ADR-0059](0059-a-scoped-recall-gives-its-scopes-to-the-warps-beneath.md): the warps beneath a scoped recall
get its scopes.

## Decision

`IMemory` has a third member, `Scoped(scopes)`. It returns the memory within the scopes, and the memory's warps answer
within them too.

```csharp
var scoped = memory.Scoped(scopes);
```

`WarpedMemory` gives its warps the scopes and also scopes the memory it wraps. Every other memory scopes its recall and
memorizing. `ScopedMemory` stays for a memory that is given its own warps.

## Why

An application had to pass its warps twice: to the memory and to the `ScopedMemory`. Every example passed
`new EmptyWarps()`, so no warp ran within a scope.

A warp answers its own query and narrows by the scopes it is given
([ADR-0049](0049-a-warp-narrows-by-the-scopes-it-is-handed.md)). So every warp of a memory works within every scope, and
there is nothing left to choose.

## Consequences

- A warp of a memory runs within its scopes. Before, it only ran if you passed it to the scoped memory again.
- A memory scoped twice keeps both scopes.
- `MemoryEnvelope` takes a function that scopes. If you only give it recall and memorizing, both are scoped.
- A memory built from a running branch, `new AsMemory(recall, new AsMemorizing(branch))`, answers through the warps
  beneath its recall, within its scopes.

## Rejected

- **The application keeps the warps in one object and names it twice.** It still has to name it twice.
- **A property of `IMemory` that returns its warps.** An interface declares no property, and the caller would compose
  what the memory can compose itself.

## Measured

Operations a second at 50 000 posts, eight at once, Release, Postgres 16 in Docker on macOS, one run:

| | RAM | File | Postgres |
| --- | --- | --- | --- |
| Point reads | 401 597 | 22 883 | 10 919 |
| Point reads within a scope | 560 986 | 23 169 | 10 459 |
| Commits of one post | 74 070 | 230 | 2 617 |
| Commits of one post within a scope | 50 517 | 217 | 1 962 |
| A count through its warp | | | 3 669 |
| A count through its warp within a scope | | | 3 940 |

The scoped commits ran after the others, so the memory had more posts by then.
