---
status: accepted
---

# A memory memorizes through new branches

Amends [ADR-0007](0007-writing-has-its-own-entry.md): the entry is named.

Amended by [ADR-0051](0051-a-memory-scopes-itself-and-takes-its-warps-along.md): a memory has a third member, `Scoped`.

## Decision

The writing side of a memory is `IMemorizing`, and it gives a branch through `NewBranch()`. A writing use case takes
it. `memory.NewBranch()` is a `MemoryBranch`, made on first use.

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

`memory.Branches().Branch()` read as a collection of branches that exist. The object is a source of new ones. A
memory recalls and memorizes, so both sides now carry its picture.

## Consequences

- `IBranches` and its classes carry `Memorizing`: `StoreMemorizing`, `ScopedMemorizing`, `AsMemorizing`.
- `NewBranch` says that every call gives a fresh branch.
- A use case shows by `IMemorizing` that it writes.

## Rejected

- `ITrunk`: a second picture beside the memory.
- `IWriting`: a literal word, and `Apia.Ram` holds an `IWriting` already.
- `IRemembering`: the word means answering again with an earlier answer, and reads like recall.
- `IMemory.NewBranch()` alone: a use case would take the whole memory and read past its branch.
