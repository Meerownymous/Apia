---
status: accepted
---

# A memory memorizes through new branches

Amends [ADR-0007](0007-writing-has-its-own-entry.md): the entry gets a name.

Amended by [ADR-0051](0051-a-memory-scopes-itself-and-takes-its-warps-along.md): a memory has a third member, `Scoped`.

## Decision

The writing side of a memory is `IMemorizing`, and you get a branch from it with `NewBranch()`. A use case that writes
takes an `IMemorizing`. `memory.NewBranch()` returns a `NewBranch`, which is made on first use.

```csharp
public interface IMemory
{
    IRecall Recall();
    IMemorizing Memorizing();
}

public sealed class PostCreation(IMemorizing memorizing)
{
    // var branch = memorizing.NewBranch();
}
```

## Why

`memory.Branches().Branch()` sounded like a collection of existing branches, but the object makes new ones. A memory
recalls and memorizes, so now both sides are named after what a memory does.

## Consequences

- `IBranches` and its classes are now named `Memorizing`: `StoreMemorizing`, `ScopedMemorizing`, `AsMemorizing`.
- The name `NewBranch` says that every call gives you a fresh branch.
- If a use case takes an `IMemorizing`, you know that it writes.

## Rejected

- `ITrunk`: a second metaphor next to the memory.
- `IWriting`: a literal word, and `Apia.Ram` already has an `IWriting`.
- `IRemembering`: the word means giving an earlier answer again, and it sounds like recall.
- Only `IMemory.NewBranch()`: a use case would take the whole memory and could read past its branch.
