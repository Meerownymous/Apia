---
status: accepted
---

# Code that only tests use is in Apia.Test.Shared

Amended by [ADR-0033](0033-a-memory-is-composed-of-blueprints.md): `ITheoryMemory` builds a memory from `IBlueprint`.

## Decision

`tests/Apia.Test.Shared` has the objects that tests use and no application does. Every test project of the repository
references it. It has the plantables of [ADR-0029](0029-a-scenario-is-planted-beside-the-blueprint.md) and
`ITheoryMemory`: one backend at one location, in which a theory builds its memories.

```csharp
[SkippableTheory]
[ClassData(typeof(TheoryMemoryBundle))]
public async Task Memory_HoldsWhatABranchCommits(ITheoryMemory backend)
{
    var memory = new EntityBlueprint<User>(user => user.UserId)
        .In(backend);
}
```

## Why

The library's projects contain what an application composes. Only the tests used the storages, which built a memory from
identities. An application builds its memory with the constructor of its backend.

## Consequences

- Supersedes [ADR-0028](0028-a-blueprint-is-built-in-a-storage.md): `IStorage`, `RamStorage`, `FileStorage` and
  `PostgresStorage` became `ITheoryMemory`, `RamTheoryMemory`, `FileTheoryMemory` and `PostgresTheoryMemory`.
- `IIdentifiedMemories` of the tests had the same member, so we merged it into `ITheoryMemory`.
- `TheoryMemoryBundle` has a theory memory for every backend. `DurableTheoryMemoryBundle` has those that outlive their
  process.
- On File and Postgres, all memories of one theory memory share their entities. Each memory of `RamTheoryMemory` starts
  empty.
