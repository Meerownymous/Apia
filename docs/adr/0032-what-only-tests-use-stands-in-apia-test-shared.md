---
status: accepted
---

# What only tests use stands in Apia.Test.Shared

Amended by [ADR-0033](0033-a-memory-is-composed-of-blueprints.md): `ITheoryMemory` builds a memory from `IBlueprint`.

## Decision

`tests/Apia.Test.Shared` holds the objects that tests use and no application does. Every test project of the repository
references it. It holds the seeding of [ADR-0029](0029-a-scenario-is-planted-beside-the-blueprint.md) and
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

The library's projects hold what an application composes. A storage that builds a memory from identities served tests
alone. An application builds its memory with the constructor of its backend.

## Consequences

- Supersedes [ADR-0028](0028-a-blueprint-is-built-in-a-storage.md): `IStorage`, `RamStorage`, `FileStorage` and
  `PostgresStorage` became `ITheoryMemory`, `RamTheoryMemory`, `FileTheoryMemory` and `PostgresTheoryMemory`.
- `IIdentifiedMemories` of the tests had the same member and went into `ITheoryMemory`.
- `TheoryMemoryBundle` holds a theory memory on every backend. `DurableTheoryMemoryBundle` holds those that outlive
  their process.
- Memories of one theory memory share their entities on File and Postgres. Each memory of `RamTheoryMemory` starts
  empty.
