# Design rules

The general rules of this repo live in the Home repo of its maintainer, which is private. Its files are `naming.md`,
`csharp-design.md`, `csharp-stack.md`, `writing.md` and `workflow.md`. This file keeps what Apia adds to them or does
differently.

[Snippers](https://github.com/Meerownymous/Snippers) holds the build to the general rules, and its message links to the
page of the rule. [Analyzers](#analyzers) lists the rules that Apia adds, and what it lets pass.

`CLAUDE.md` states the same rules under the same headings for agents, so a change to a rule changes both files.

## Objects

- A type argument is an interface or a record. A class of the code, abstract or not, is named by the interface it
  implements: `IEntities<IBlob<Poster>>`, where `AsBlob<Poster>` stood
  ([SNIP1019_ClassArgument](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1019_ClassArgument.md)).
- A branch and the parts it stages through, such as `KeyedStaging` and `LocationNotingContents`, add to their
  collections after construction ([ADR-0034](adr/0034-several-tasks-may-use-one-branch-at-once.md)). They are the
  exception to the Home rule that nothing changes after it is built.

### Types are settled at compile time

- A cast stands only where a third-party API hands over an object or a base interface, in the statement that takes it
  over. A source for anything by design may cast too: `StickyObjectSource`, `EntityScopes`, `ReadableValues`.
- Ask `EntityMembers` or `IsEntityMember` which member an expression names, and `ExceptionChain` for the inner
  exceptions of a failure. `PostgresCommit` alone walks an `AggregateException` itself.
- SNIP1022_ClassQuestion gives way where a platform tells things apart by class alone, or where an interface or a map
  serves every entity. A type pattern that names a case on the `Value` of a `OneOf` passes SNIP1022_ClassQuestion by itself:
  `is { Value: Stale stale }`.

### Interfaces

- `src/Apia` holds only interfaces that every backend shares. What one backend needs stays in its project.

### Null

- Null stays at the border of a third-party API, and is replaced there at once. What the API answers goes through
  `NullFallback`, which works on the value or takes the fallback, or through `NoNull`, which throws where it is missing.
  `NullFallback` alone compares with null, and these two alone take a `?`:
  `IndexedValues.WithoutNullable`.
- What may be missing is an array that may be empty, `Func<T, object[]>`, or a `OneOf` where the caller has to handle
  it. A signature carries no `?` (SNIP1026_NullableSignature).
- Apia still stores an entity of an app with a `?`. `Booking` and `MeasuredPicture` of the tests hold it to that.
- Whoever leaves the refusal to an exception takes `branch.CommitOrThrow()` or `entities.EntityOrThrow(id)`.
- `memory.Commit(async branch => …)` and `memory.CommitOrThrow(…)` run a block on a new branch and commit it.
  APIA7002 warns of a commit whose outcome nothing reads.

## Names

- The pillars of the library are pictures and carry its story: `Memory`, `Recall`, `Blueprint`, `Branch`, `Warp`. Each
  lends its picture to the names around it: a memory memorizes, a blueprint imprints, a warp bypasses.
- A participle names its doer by the verb, which belongs to one pillar alone: blueprints imprint, warps warp, scopes
  scope. So `ImprintedMemory` stands beside `WarpedMemory` and `ScopedMemory`.
- SNIP4001 to SNIP4010 hold the build to the names. The classes of `ICondition`, `IFact` and `IUseCase` leave the
  noun out, as [Exceptions to Snippers](#exceptions-to-snippers) says.

### Words

The [glossary](../GLOSSARY.md) holds the words of the domain and those to avoid. Beside `given` and `inner`, these are
the words for what objects do. The first four are standing adjectives:

| Word | Meaning |
| --- | --- |
| `staged` | waiting to be written |
| `stored` | written, and there for everyone |
| `saved`, `removed` | handed over to be written, to be deleted |
| `Noting` | writing down what passes, into what it is given |
| `Staging` | laying changes ready to be written |
| `Verifying` | letting pass what holds, and throwing at the rest |
| `Filtering` | letting pass what holds, and dropping the rest |
| `Resolving` | putting the value in place of what stands for it |
| `TurnTaking` | running while it holds a turn of a guard |
| `Remembering` | answering again with what it answered before |
| `Forbidding` | answering that it is not allowed |
| `Belonging` | planted along with the entity it belongs to |

## Composition

### Decorate and compose

- A smart returns a new object of the class with its name (STRICT1025). The smarts that answer a `Task` run what they
  extend: `OutcomeSmarts`, `CommitSmarts`, `CommitOrThrow` and `EntityOrThrow`. A smart of a feature answers the
  blueprint, so that the next one can follow.
- What a memory does for one entity beyond storing it is a feature of that entity's blueprint (`IFeature`):
  `BlobFeature`, `SeldomWrittenFeature`. A new option of a memory looks there before it adds a constructor parameter.
- A feature has a smart that hands it to the blueprint of its entity: `.SeldomWritten()`, `.WithBlobs()`. The
  array of features in the constructor stays beside it.
- A blueprint and a feature set a memory up: they decorate its stores and its memory, and answer nothing at run time.
  What runs is the work of the store they decorate: the store of a seldom written entity counts its own commits.
- A decorator, a scope or a test fixture that a second project would write again stands once, in the library or in
  `tests/Apia.Test.Shared`: `CommitDelayingMemorizing`, `OwnerScopes`, `ChangeForbiddingScopes`, and the fresh memories
  of every backend in `Apia.Test.Shared.Backends`. A project keeps what speaks its own domain.

### Envelope

- A lambda states no generic member. So a class whose interface has one, such as `IRecall` or `IStores`, implements it
  by itself ([ADR-0058](adr/0058-a-class-wears-the-envelope-of-its-interface.md)). SNIP1020_Envelope holds the build to the
  envelope.
- The scopes of an entity state their rule once, as an expression, where it holds for reading, saving and removing:
  `ScopesEnvelope(new EntityScopes<Post>(post => post.AuthorId == authorId))`.
- A bundle lists its scopes flat, and the first that covers an entity decides:
  `ScopesEnvelope(new AuthorScopes(userId), new CommenterScopes(userId))`.
- `IGuard` has a class that takes the lambda, so every other guard wears the envelope:
  `GuardEnvelope(new LambdaGuard(async work => …))`, as `src/Apia.File/JoinedGuard.cs` does.
- On a path every read takes, the lambda leaves the work unwrapped: `LambdaPairGuard` in
  `src/Apia/Memory/Store/ProcessGuard.cs`.

### A shared parameter becomes a decorator

```csharp
new WarpedMemory(                // answers queries through the warps
    warps,
    blueprint.Imprinted(         // adds what the features of the entities bring
        memory(blueprint.Identities(), blueprint.Indexes()),
        contents
    )
)
```

- `ScopedMemory` lays `WarpedMemory` around what its scopes let through
  ([ADR-0037](adr/0037-warps-stand-around-a-memory.md)).
- A memory is scoped by itself, `memory.Scoped(scopes)`, and takes its warps along. `ScopedMemory` is for a memory that
  is handed warps of its own ([ADR-0051](adr/0051-a-memory-scopes-itself-and-takes-its-warps-along.md)).

## One composition for every backend

The memory of every backend is composed of the same shared parts. A backend brings its stores, its
commit and the contents of its blobs:

```csharp
new AsMemory(
    new AsRecall(new AllStoredEntities(stores)),
    new StoreMemorizing(
        stores,
        identities,
        commit
    )
)
```

- `ImprintedMemory` stands around it: it states the identities of the entities, adds their features and answers queries
  through the warps.

## Query

- A query is a class that wears `AggregateQueryEnvelope` or `ProjectionQueryEnvelope`, and its name ends in `Query`.
- A count is a `CountQuery`, and an app writes no warp for it. Its terms alone stand outside the query
  ([ADR-0082](adr/0082-a-count-needs-no-warp-of-its-own.md)).
- A warp's name ends in `Warp`: `GivenPostCountWarp`.
- A query keeps the values it asks with private. A query that a warp answers hands them as a record named `Terms`,
  nested in the query. It hands them to the `TermedAggregateQuery` or `TermedProjectionQuery` it is made of:
  `tests/Apia.Tests/Query/LatestPostsQuery.cs`. A query without a warp needs no terms and stays a lambda.
- A query that a warp answers and that asks with no values names itself:
  `new UntermedAggregateQuery<AllPostsQuery, Post>(recall => …)`. Its warp is made for `NoTerms<AllPostsQuery>`
  ([ADR-0088](adr/0088-a-query-without-values-names-itself.md)).
- A warp wears `AggregateWarpEnvelope` or `ProjectionWarpEnvelope`, made for the `Terms` of its query:
  `NarrowFirstPostsWarp`, `GivenAllPostsWarp`. It names those `Terms`; only an abstract warp leaves them open as a
  type parameter.
- A warp narrows every entity it reads past its recall by the scopes it is handed: `new IsInScope<Post>(scopes)`, or
  `new ScopedPostgresRows<Post>(documents, scopes)` in SQL ([ADR-0081](adr/0081-a-scope-says-how-far-it-narrows.md)).
  Its results are included, ahead of any limit. Where it asks for an entity whose scope states no condition, the query
  answers itself.

## Application

### Use case

`examples/Timelines/UseCases/Posts/Tagging/PostTagging.cs` shows one.

- `UseCaseEnvelope` hands a use case the `IAnswer` it states its requirements with.
- A like is a `Like`, where `post with { Likes = post.Likes + 1 }` stood. APIA7001 warns of the latter
  ([ADR-0062](adr/0062-the-package-warns-of-a-hot-entity.md)).
- `examples/SocialNetwork/UseCases/ContextScopes.cs` shows the scopes of a bounded context.
- `OwnedUseCase` runs a use case in a memory scoped to the person who wishes it. One `OwnerScopes` per entity names the
  owner: `new OwnerScopes<Post>(post => post.OwnerId, ownerId)`.
- A step that several use cases take is a private method in each.
- A use case whose commit goes stale runs once more, decided afresh on a fresh branch with fresh scopes, and answers
  as that run does. A second stale commit answers the refusal. A decorator around the whole run does it:
  `memory.ScopedUseCase(…).RetryingWhen(outcome => outcome is { Value: StalePlan })` in `examples/ResourcePlanning`.

### Reading

- `EntitySmarts` gives the entities of a branch and of a memory the same way: `branch.Entities<Post>()` is an
  `EntitiesOfBranch<Post>`.
- An aggregate query is asked of a branch or a memory: `branch.Aggregate(new TagsByPostsQuery(postIds))` is an
  `AggregateOfBranch`. A projection is asked of a recall: `branch.Recall().Projection(…)`.

### Folders

- The examples keep their entity folders under `UseCases`: `examples/Timelines/UseCases`.
- The examples keep their blueprint in `Memory`: `examples/Timelines/Memory`. What one backend alone uses has a folder
  of that backend beneath it: `examples/SocialNetwork/Memory/Postgres`.
- An entity's identity has a name that ends in `Identity`.
- A use case that changes something is named for what it does, the entity first: `TimelineCreation`, `PostTagging`.
  One that reads is named for what it hands back and by what: `PostsByTimeline`, `TimelinesByOwner`.

## Tests

- The whole suite runs against a real Postgres, with nothing skipped.
- A suite that holds a surface to its promises is named for what it holds to.
- An entity made for tests stands in `Entities`.

### Scenario

A test starts from entities planted into the memory, and runs only the use case it tests.

```csharp
await new Seed<Timeline>(
    travel,
    new BelongingPost(
        "Café Central",
        new BelongingTags("vienna")
    )
).Plant(memory);
```

- What belongs to an entity is handed to its seed as `IBelonging<T>`, so the test shows the whole situation. Its name
  begins with `Belonging`: `BelongingTags`.
- A `Scenario` plants several seeds as one. A situation that comes up often is a class wearing `PlantableEnvelope`:
  `examples/Timelines.Tests/Scenarios`.

## Code shape

### Flow

- An iterator yields where its elements come from, in as many places as it streams from. `KeyedStaging` yields a
  staged save, a stored entity and the staged saves left at the end. Joining them in one `yield return` made a stream
  for each element and cost a tenth more ([ADR-0041](adr/0041-a-read-streams-entities-in-the-order-of-their-ids.md)).
- `OutcomeSmarts` chains and matches what is still on its way, so an expression keeps its one await:
  `await recall.Entities<Post>().Entity(id).Match(post => post.OwnerId == ownerId, _ => false)`.
- A union is spelled once, where it is declared. Where its case is an interface, `FromT0` spells it once more, for C#
  converts no interface to it by itself: `EntityScopes.Scope<T>`.
- Where `Match` cannot infer its result from its cases, a conditional takes its place and is typed by its target:
  `await branch.Commit() is { Value: Stale stale } ? stale : tag`.
- A local is declared where it is read twice, or where its value cannot stand where it is read.
  [SNIP3002_SingleUseLocal](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP3002_SingleUseLocal.md) warns of every other
  one, and its page lists where a local stays.

### Layout

SNIP2001 to SNIP2008 check the layout in every file, tests and examples included. Their
[pages](https://github.com/Meerownymous/Snippers/tree/main/docs/rules) show each detail.

```csharp
await recall
    .Aggregate(
        new PostsAndLabelsQuery(
            new TaggedPostsQuery(wish.OwnerId, wish.Label)
        )
    ).ToListAsync()
```

## Prose

[`docs/writing.md`](writing.md) holds the forms and the limits that Apia's checks hold a text to.
`scripts/prose-check` and SNIP4008_OneSentenceComment hold the build to it.

## Working on a change

- A rule of Apia is written here and in `CLAUDE.md`. A rule for every repo goes to the Home repo, and its analyzer
  to Snippers.

## Analyzers

`Snippers.Harsh` runs on every project of the solution and holds it to the general rules, SNIP1001 to SNIP5002. Each
rule has a page with its reason, an example and its severity:
[docs/rules](https://github.com/Meerownymous/Snippers/tree/main/docs/rules).

`Apia.Rules` runs on every project of the solution but itself, and holds the rules for queries and warps:

| ID | Build | Rule |
| --- | --- | --- |
| APIA6001 | fails | A query is made of terms that are a record named `Terms`, nested in that query, or it names itself. |
| APIA6002 | fails | A warp is made for the `Terms` of a query of its own kind and result, or for its `NoTerms`; only an abstract warp leaves them open as a type parameter. |
| APIA6003 | fails | A query that declares `Terms` is made of a termed query of them. |

`Apia.Modelling` goes out with the package of Apia. It runs on every project here, the analyzers and their tests
excepted ([ADR-0062](adr/0062-the-package-warns-of-a-hot-entity.md)).

| ID | Build | Rule |
| --- | --- | --- |
| APIA7001 | warns | A saved entity gets no number and no collection made from its own old value. |
| APIA7002 | warns | The outcome of a commit is read. |

### Exceptions to Snippers

`.editorconfig` names what passes a rule everywhere or in a whole project:

| Rule | What passes | Why |
| --- | --- | --- |
| [SNIP4001_InterfaceNoun](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP4001_InterfaceNoun.md) | the classes of `ICondition`, `IFact` and `IUseCase` | A condition and a fact are named for what they state, and a use case for what it does. |

A single place passes behind a pragma, and this table gives the reason:

| Rule | What passes | Why |
| --- | --- | --- |
| [SNIP1008_EmptyObject](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1008_EmptyObject.md) | `NoTerms` | The query it names tells its terms from those of every other query. |
| [SNIP1002_InterfaceCount](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1002_InterfaceCount.md) | an operation of Marten that translates failures too | Marten asks the operation itself, and offers no other way. The class stays at that border and does nothing else. |
| [SNIP1003_InterfaceRequired](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1003_InterfaceRequired.md), [SNIP1009_RecordBehaviour](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1009_RecordBehaviour.md), [SNIP1010_PublicMember](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1010_PublicMember.md) | the results in `tests/Apia.Tests/Foreign` | Each stands for a result of an app without Snippers, and is no model for our code. |
| [SNIP1016_NullLiteral](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1016_NullLiteral.md) | `NullFallback` | A third-party API answers null, and this class alone takes it: [Null](#null). |
| [SNIP1026_NullableSignature](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1026_NullableSignature.md) | `NullFallback` and `NoNull` | A third-party API answers null, and these two alone take it: [Null](#null). |
| [SNIP1021_Cast](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1021_Cast.md) | the object that `StickyObjectSource` keeps under its type, and the own scope that `EntityScopes` hands over as the kind asked | C# ties neither the key of a map to its value nor an interface open to any entity to one, and both are sources for anything by design. Scopes are made for each request, and a map in each made an ask 28 % slower. |
| [SNIP1022_ClassQuestion](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1022_ClassQuestion.md) | an object made for one entity behind an interface open to any | The type alone links the two. |
| [SNIP1021_Cast](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1021_Cast.md) | the statement that takes over a value of Marten or Roslyn | The API hands it over as an object or as a base interface. |
| [SNIP1022_ClassQuestion](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1022_ClassQuestion.md) | a value that .NET, Marten or an expression hands over as an object | Its class alone tells what it is. |
| [SNIP1021_Cast](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1021_Cast.md), [SNIP1022_ClassQuestion](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1022_ClassQuestion.md) | the values that `ReadableValues` writes | It writes values of any class by design. |
| [SNIP1022_ClassQuestion](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1022_ClassQuestion.md) | the terms of a query and its warp, and the class of a query in `WarpedMemory` | A query meets every warp by design, and the warp of a class of queries reads the same entities. |
| [SNIP1022_ClassQuestion](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1022_ClassQuestion.md) | the scope that a blob takes from its details, in `JoinedScopes` | `IScopes` answers both as an `IScope<T>`, which names no origin, so its class alone tells the scope of the details from a given one. |
| [SNIP1022_ClassQuestion](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1022_ClassQuestion.md) | the class of a document, in `DirectUpsertOperation` | Marten records it beside each document, and a store is open to any entity. |
| [SNIP1025_InstantiatingSmart](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1025_InstantiatingSmart.md) | the extension methods of `OutcomeSmarts` and `CommitSmarts` | They answer a `Task`, and no class of ours is one. |
| [SNIP1025_InstantiatingSmart](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1025_InstantiatingSmart.md) | `CommitOrThrow` in `BranchSmarts`, `EntityOrThrow` in `EntitySmarts` | They answer a `Task`, and no class of ours is one. |
| [SNIP1025_InstantiatingSmart](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1025_InstantiatingSmart.md) | the extension methods that add a feature to a blueprint, such as `.SeldomWritten()` | They answer an `EntityBlueprint`, so that the next one can follow. |
| [SNIP1030_MutableState](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1030_MutableState.md) | the refusals in `BatchCommittingTransformOperation`, and the position in the raw data stream of `PostgresContents` | Marten hands over its refusals after the operation is built, and a `Stream` of .NET keeps its position. |
| [SNIP1030_MutableState](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1030_MutableState.md) | `BlobBranch`, `RememberingBranch` and `RotatedRevisionIds` | Each keeps what a later call depends on: whether a read has ended, what is remembered since the last write, and whose turn it is. |
