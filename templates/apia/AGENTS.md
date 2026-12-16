# Working with Apia

A use case reads and writes entities through a memory. The memory is composed once, in RAM, on files or on Postgres.

## Before you add a member to an entity

Ask: may many people change it at once? Where they may, all but one commit are `Stale`.

| You have | Model it as |
| --- | --- |
| A count, such as likes or views | One entity for each event, and a query that counts them |
| A limited supply, such as a stock or seats | One entity for each unit |
| A value that one person changes | A member of the entity |

APIA7001 warns of a member made from its own old value. Where one writer owns it, suppress the warning and say why.

## Before you finish a use case that writes

Write a test in which two wishes overlap. `PostLikingTests` in the template `apia` shows one:

```csharp
new CommitDelayingMemorizing(
    memory.Memorizing(),
    () => new PostLiking(memory.Memorizing()).Run(new(bob, postId))
)
```

The second wish runs whole between the reads and the commit of the first.

## Match on an answer still on its way

Where the result has to be named, name every type argument:

```csharp
await branch.Recall()
    .Entities<Post>()
    .Entity(postId)
    .Match<Post, NotFound, OneOf<Post, NoSuchPost>>(
        post => post,
        _ => new NoSuchPost(postId)
    );
```

## Namespaces

| Namespace | Holds |
| --- | --- |
| `Apia` | `memory.NewBranch()`, and `Match` on an answer still on its way |
| `Apia.Memory` | `IMemory`, `IRecall` |
| `Apia.Memory.Branch` | `IMemorizing`, `IBranch`, `CommitDelayingMemorizing` |
| `Apia.Memory.Branch.Commit` | `Committed`, `Stale` |
| `Apia.Memory.Store` | `NotFound` |
| `Apia.Memory.Blueprint` | `EntityBlueprint`, `BlueprintEnvelope` |
| `Apia.Indexes` | `EntityIndexes` |
| `Apia.Query` | `ProjectionQueryEnvelope`, `AggregateQueryEnvelope` |
| `Apia.Ram`, `Apia.File`, `Apia.Postgres` | `RamMemory`, `FileMemory`, `PostgresMemory` |
