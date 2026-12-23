# Working with Apia

A use case reads and writes entities through a memory. The memory is composed once, in RAM, on files or on Postgres.

## Before you add a member to an entity

Ask: may many people change it at once? Then all but one of the commits that overlap are `Stale`, and APIA7001 warns.

| You have | Model it as |
| --- | --- |
| A count, such as likes or views | One entity for each event, and a `CountQuery` over them |
| A limited supply, such as a stock or seats | One entity for each unit |
| A value that one person changes | A member of the entity; suppress APIA7001 there and say why |

## Before you finish a use case that writes

Write a test in which two wishes overlap, and count what is stored. Here Bob's like runs whole between the reads and the
commit of the like around it:

```csharp
new CommitDelayingMemorizing(
    memory.Memorizing(),
    () => new PostLiking(memory.Memorizing()).Run(new(bobId, postId))
)
```

## Read the outcome of a commit

A commit that is `Stale` has written nothing. Answer it with `Match`, or write `memory.CommitOrThrow(async branch => …)`.
APIA7002 warns of a commit whose outcome nothing reads.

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
| `Apia` | `memory.CommitOrThrow(…)`, `memory.NewBranch()`, and `Match` on an answer still on its way |
| `Apia.Memory` | `IMemory`, `IRecall` |
| `Apia.Memory.Branch` | `IMemorizing`, `IBranch`, `CommitDelayingMemorizing` |
| `Apia.Memory.Branch.Commit` | `Committed`, `Stale` |
| `Apia.Memory.Store` | `NotFound` |
| `Apia.Memory.Blueprint` | `EntityBlueprint`, `BlueprintEnvelope` |
| `Apia.Indexes` | `EntityIndexes` |
| `Apia.Query` | `CountQuery`, `ProjectionQueryEnvelope`, `AggregateQueryEnvelope` |
| `Apia.Ram`, `Apia.File`, `Apia.Postgres` | `RamMemory`, `FileMemory`, `PostgresMemory` |
