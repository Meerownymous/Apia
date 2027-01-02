# Design rules

The general rules of this repo live in the Home repo of its maintainer, which is private. Its files are `naming.md`,
`csharp-design.md`, `csharp-stack.md`, `writing.md` and `workflow.md`. This file contains what Apia adds to them or does
differently.

[Snippers](https://github.com/Meerownymous/Snippers) checks the general rules in the build, and each message links to
the page of the rule. [Analyzers](#analyzers) lists the rules that Apia adds and the exceptions it allows.

`CLAUDE.md` has the same rules for agents under the same headings. If you change a rule, change it in both files.

## Objects

- A type argument is an interface or a record. For a class of our code, abstract or not, use the interface it
  implements: `IEntities<IBlob<Poster>>`, so `IBlob<Poster>` instead of `AsBlob<Poster>`
  ([SNIP1019_ClassArgument](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1019_ClassArgument.md)).
- A branch and the parts it stages through, such as `KeyedStaging` and `LocationNotingContents`, add to their
  collections after construction ([ADR-0034](adr/0034-several-tasks-may-use-one-branch-at-once.md)). They are the
  exception to the Home rule that nothing changes after it is built.

### Types are settled at compile time

- Cast only where a third-party API gives us an object or a base interface, in the statement that receives it. A source
  that is designed for any type may cast too: `StickyObjectSource`, `EntityScopes`, `ReadableValues`.
- Ask `EntityMembers` or `IsEntityMember` which member an expression names, and `ExceptionChain` for the inner
  exceptions of a failure. Only `PostgresCommit` walks through an `AggregateException` itself.
- SNIP1022_ClassQuestion doesn't apply where a platform tells things apart only by their class, or where an interface or
  a map serves every entity. It also allows a type pattern that names a case on the `Value` of a `OneOf`:
  `is { Value: Stale stale }`.

### Interfaces

- `src/Apia` contains only interfaces that every backend shares. What only one backend needs stays in the project of
  that backend.

### Null

- Null stays at the border of a third-party API, and we replace it there right away. Pass what the API returns through
  `NullFallback`, which uses the value or the fallback, or through `NoNull`, which throws if there is no value. Only
  `NullFallback` compares with null, and only these two take a `?`: `IndexedValues.WithoutNullable`.
- For something that may be missing, use an array that may be empty, `Func<T, object[]>`, or a `OneOf` if the caller has
  to handle it. A signature never has a `?` (SNIP1026_NullableSignature).
- An entity of an app may still have a `?`, and Apia stores it. `Booking` and `MeasuredPicture` in the tests check this.

### Outcomes

- An expected outcome that the code can't settle itself is a value in the return type, up to the edge of the app. The
  edge answers it, as an endpoint makes a status of it. So the signature shows every outcome, and the compiler asks for
  each one.
- An exception only reports what the caller can't expect, such as a lost connection or a broken promise of the code.
- Name the answer where you ask: `branch.CommitOr(new Conflict(…))`, `entities.EntityOr(id, new NoSuchPost(id))`.
- `memory.Commit(async branch => …)` and `memory.CommitOr(async branch => …, answer)` run a block on a new branch and
  commit it. APIA7002_UnreadCommit warns if nothing reads the outcome of a commit.

## Names

- The pillars of the library are pictures that tell its story: `Memory`, `Recall`, `Blueprint`, `Branch`, `Warp`. The
  names around a pillar use its picture: a memory memorizes, a blueprint imprints, a warp bypasses.
- Never give a folder in `src` the name of a .NET type. Its namespace would hide the type: `Apia.Assembly` hides
  `System.Reflection.Assembly` in every file under `Apia`.
- A participle in a name tells you who did it, because each verb belongs to only one pillar: blueprints imprint, warps
  warp, scopes scope. So there are `ImprintedMemory`, `WarpedMemory` and `ScopedMemory`.
- SNIP4001 to SNIP4010 check the names in the build. The classes of `ICondition`, `IFact`, `IUseCase`, `ICraft` and
  `IEffect` have no noun in their names, as [Exceptions to Snippers](#exceptions-to-snippers) says.

### Words

The [glossary](../GLOSSARY.md) lists the words of the domain and those to avoid. Besides `given` and `inner`, we use
these words for what objects do. The first four are fixed adjectives:

| Word | Meaning |
| --- | --- |
| `staged` | waiting to be written |
| `stored` | written, and there for everyone |
| `saved`, `removed` | passed on to be written, to be deleted |
| `Noting` | writing down what passes through, into the object it is given |
| `Staging` | getting changes ready to be written |
| `Verifying` | letting through what is valid, and throwing for the rest |
| `Filtering` | letting through what matches, and dropping the rest |
| `Resolving` | replacing a placeholder with its value |
| `TurnTaking` | running while it has a turn of a guard |
| `Remembering` | giving the same answer again as before |
| `Forbidding` | answering that it is not allowed |
| `Belonging` | planted along with the entity it belongs to |

## Composition

### Decorate and compose

- A smart returns a new object of the class that it is named after (SNIP1025_InstantiatingSmart). It leaves out what its
  object already says: `blob.Mapped(…)` makes a `MappedBlob`. A new smart goes below its class, in the same file and in
  a `partial` extension class. The smarts that return a `Task` run what they extend: `OutcomeSmarts`, `CommitSmarts`,
  `CommitOr`, `EntityOr` and `SaveBlob`. A smart of a feature returns the blueprint, so that you can chain the next one.
- If a memory does more for an entity than store it, that is a feature of the entity's blueprint (`IFeature`):
  `BlobFeature`, `SeldomWrittenFeature`. If a memory needs a new option, check whether it can be a feature before you
  add a constructor parameter.
- A feature has a smart that adds it to the blueprint of its entity: `.SeldomWritten()`, `.WithBlobs()`. The constructor
  keeps its array of features as well.
- Blueprints and features only set up a memory: they decorate its stores and the memory itself, and answer nothing at
  run time. The decorated store does the work at run time: the store of a seldom written entity counts its own commits.
- If a second project would need the same decorator, scope or test fixture, write it only once: in the library or in
  `tests/Apia.Test.Shared`: `CommitDelayingMemorizing`, `OwnerScopes`, `ChangeForbiddingScopes`, and the fresh memories
  of every backend in `Apia.Test.Shared.Backends`. A project keeps what belongs to its own domain.

### Envelope

- A lambda can't implement a generic member. So if an interface has one, as `IRecall` and `IStores` do, a class
  implements it directly. SNIP1020_Envelope checks in the build that every other class wears the envelope.
- A call through an envelope costs about 4 ns, and a new object costs a function for each member. So whatever wraps an
  entity is created only once.
- If the same rule applies to reading, saving and removing, the scopes of an entity state it once, as an expression:
  `ScopesEnvelope(new EntityScopes<Post>(post => post.AuthorId == authorId))`.
- A bundle lists its scopes flat, and the first one that covers an entity decides:
  `ScopesEnvelope(new AuthorScopes(userId), new CommenterScopes(userId))`.
- `IGuard` has a class that takes a lambda, so every other guard wears the envelope:
  `GuardEnvelope(new LambdaGuard(async work => …))`, as `src/Apia.File/JoinedGuard.cs` does.
- On a path that every read takes, the lambdas don't wrap the work: `LambdaPairGuard` in
  `src/Apia/Memory/Store/ProcessGuard.cs`.

### A shared parameter becomes a decorator

```csharp
new WarpedMemory(                // answers queries with the warps
    warps,
    blueprint.Imprinted(         // adds the features of the entities
        memory(blueprint.Identities(), blueprint.Indexes()),
        contents
    )
)
```

- `ScopedMemory` puts `WarpedMemory` around what its scopes let through. Never put a `WarpedMemory` around a scoped
  memory: its warps read past the scopes.
- A memory scopes itself with `memory.Scoped(scopes)`, and takes its warps along. `ScopedMemory` is for a memory that
  gets its own warps.

## One composition for every backend

The memory of every backend is composed of the same shared parts. A backend provides its stores, its commit and the
contents of its blobs:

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

- `ImprintedMemory` wraps it: it provides the identities of the entities, adds their features and answers queries with
  the warps.

## Query

- A query is a class that wears `AggregateQueryEnvelope` or `ProjectionQueryEnvelope`, and its name ends in `Query`.
- A count is a `CountQuery`, and the newest entity of each key is a `NewestByKeyQuery`. An app writes no warp for them,
  and only their terms are declared outside the query ([ADR-0082](adr/0082-a-count-needs-no-warp-of-its-own.md)).
- A warp's name ends in `Warp`: `GivenPostCountWarp`.
- A query keeps the values it asks with private. If a warp answers the query, the values are a record named `Terms`,
  nested in the query. The query passes them to the `TermedAggregateQuery` or `TermedProjectionQuery` it is made of:
  `tests/Apia.Tests/Query/LatestPostsQuery.cs`. A query without a warp needs no terms and stays a lambda.
- If a warp answers a query that asks with no values, the query names itself:
  `new UntermedAggregateQuery<AllPostsQuery, Post>(recall => …)`. Its warp is made for `NoTerms<AllPostsQuery>`.
- A warp wears `AggregateWarpEnvelope` or `ProjectionWarpEnvelope`, made for the `Terms` of its query:
  `NarrowFirstPostsWarp`, `GivenAllPostsWarp`. It names those `Terms`, and only an abstract warp leaves them open as a
  type parameter.
- If a warp reads an entity without its recall, it always narrows it by the scopes it gets:
  `new IsInScope<Post>(scopes)`, or `new ScopedPostgresRows<Post>(documents, scopes)` in SQL
  ([ADR-0081](adr/0081-a-scope-says-how-far-it-narrows.md)). This includes its results, and it happens before any limit.
  If the warp asks for an entity whose scope has no condition, the query answers itself.

## Application

### Use case

`examples/Timelines/UseCases/Posts/Tagging/PostTagging.cs` shows one.

- A use case that only reads takes the `IRecall` of the memory. One that writes takes its `IMemorizing` and reads
  through its branch. Otherwise the commit can't protect the decision.
- A use case packs internal data anew: no wish and no outcome contains an entity, a record inside one or its id type.
  Otherwise the stored model shapes the API, and data gets out that nobody needs. An enum may pass.
- The outcome is nested in its use case like the `Wish`, with only the values the caller needs:
  `TimelineCreation.Created`. A single value, such as a count, goes out as it is.
- If the caller needs no value, the outcome is `Done` of Replycate, as in `PostTagging`.
- A use case has at most these two nested types. A part of one sits inside it:
  `PostsByTimeline.LabelledPost.ShownPost`.
- Every refusal has a file of its own beside the use cases, which may share it: `NoSuchPost`.
- `UseCaseEnvelope` gives a use case the `IAnswer` that it states its requirements with.
- Save a like as a `Like` instead of `post with { Likes = post.Likes + 1 }`.
  APIA7001_AccumulatingMember warns about the second form ([ADR-0062](adr/0062-the-package-warns-of-a-hot-entity.md)).
- `examples/SocialNetwork/UseCases/ContextScopes.cs` shows the scopes of a bounded context.
- `OwnedUseCase` runs a use case in a memory scoped to the person who wishes it. One `OwnerScopes` per entity names the
  owner: `new OwnerScopes<Post>(post => post.OwnerId, ownerId)`.
- If several use cases share a step, it is a use case of its own, such as `UnshownBlobDeletion` (SNIP1040_CopiedBody).
- `Stale` stays inside a use case, because it names entities with their ids. The use case returns a refusal instead. Its
  text says what happened and contains nothing stored. Take it from Replycate if one fits, such as `Conflict`.
- If the commit of a use case is stale, its caller gets that refusal. Without Eluvion, a caller that wants a new
  decision wraps the whole use case in a decorator, which runs it once more on a new branch with new scopes:
  `RetryingWhen` in `examples/ResourcePlanning`. With Eluvion, a use case repeats its own chain:
  `.RetriedOn(new Any<Conflict>(), attempts: 2)` in `examples/Timelines.Eluvion`. Never repeat a use case that reads a
  stream, such as an upload, because the second run finds it empty.

### Storage

- An app only saves, reads and deletes. How data gets to the storage, such as an upload, stays behind Apia
  ([ADR-0091](adr/0091-an-app-only-saves-a-blob.md)). A piece of raw data is saved like a whole blob:
  `branch.SaveBlob(video, new PartialContent(raw, from, blobSizeBytes))`.

### Reading

- `EntitySmarts` gives you the entities of a branch and of a memory in the same way: `branch.Entities<Post>()` is an
  `EntitiesOfBranch<Post>`.
- Ask a branch or a memory for an aggregate query: `branch.Aggregate(new TagsByPostsQuery(postIds))` is an
  `AggregateOfBranch`. Ask a recall for a projection: `branch.Recall().Projection(…)`.

### Eluvion

- Write a use case with Eluvion through the steps of `Apia.Eluvion`, such as `InBranch` and `CommittedBranch`. Of the
  projects in `src`, only that one references Eluvion, because Apia also serves use cases without it, and Eluvion works
  with any storage.
- `examples/Timelines.Eluvion` and `examples/SocialNetwork.Eluvion` contain only use cases and their steps. They take
  the entities, queries and blueprint from the example without Eluvion, and their tests are in the folder `Eluvion` of
  its test project.
- `CommittedBranch` answers `Done`, or the `Conflict` that the use case gives it if the commit is stale:
  `.Craft(new CommittedBranch(branch, new Conflict("The post changed in the meantime.")))`. The value before it is a
  class, because a struct doesn't compile there.
- `CommittedBranch<T>` answers the value instead, for a use case with a result of its own, such as an id.
- If the use case has other refusals, `CraftOrElse` puts the `Conflict` beside them:
  `.CraftOrElse(new CommittedBranch(branch, new Conflict("The post changed in the meantime.")), (_, conflict) => conflict)`.

### Folders

- The examples keep their entity folders under `UseCases`: `examples/Timelines/UseCases`.
- The examples keep their blueprint in `Memory`: `examples/Timelines/Memory`. What only one backend uses goes into a
  subfolder for that backend: `examples/SocialNetwork/Memory/Postgres`.
- The name of an entity's identity ends in `Identity`.
- Name a use case that changes something after what it does, with the entity first: `TimelineCreation`, `PostTagging`.
  Name one that reads after what it returns and by what it finds it: `PostsByTimeline`, `TimelinesByOwner`.

## Tests

- The whole suite runs against a real Postgres, and no test is skipped.
- A test commits with `AssertBranch.Commits` or `AssertMemory.Commits`, and reads one entity with `Finds` of
  `AssertMemory`, `AssertRecall` or `AssertBranch`. They fail with the names of what changed or is missing.
- If a suite checks that a surface keeps its promises, name it after what it checks.
- An entity made for tests goes into `Entities`.

### Scenario

A test starts from entities planted into the memory, and runs only the use case it tests.

```csharp
await new PlantableEntity<Timeline>(
    travel,
    new BelongingPost(
        "Café Central",
        new BelongingTags("vienna")
    )
).Plant(memory);
```

- Pass what belongs to an entity to its `PlantableEntity` as `IBelonging<T>`, so the test shows the whole situation. Its
  name begins with `Belonging`: `BelongingTags`.
- A `Scenario` plants several of them as one. A situation that comes up often is a class wearing `PlantableEnvelope`:
  `examples/Timelines.Tests/Scenarios`.

## Code shape

### Flow

- An iterator has a `yield return` at each place its elements come from. `KeyedStaging` yields a staged save, a stored
  entity and the staged saves left at the end. When we joined them in one `yield return`, each element got its own
  stream, and the read cost a tenth more ([ADR-0041](adr/0041-a-read-streams-entities-in-the-order-of-their-ids.md)).
- `OutcomeSmarts` chains and matches a result that is still on its way, so an expression only needs one await:
  `await recall.Entities<Post>().Entity(id).Match(post => post.OwnerId == ownerId, _ => false)`.
- Write out a union once, where you declare it. If its case is an interface, write it out once more with `FromT0`,
  because C# doesn't convert an interface to a union by itself: `EntityScopes.Scope<T>`.
- If `Match` can't infer its result from its cases, use a conditional instead, which gets its type from its target:
  `await branch.Commit() is { Value: Stale } ? new Conflict("The post changed in the meantime.") : new Done()`.
- Declare a local only if it is read twice, or if its value can't be written where it is read.
  [SNIP3002_SingleUseLocal](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP3002_SingleUseLocal.md)
  warns about every other one, and its page lists where such a local is fine.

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

[`docs/writing.md`](writing.md) contains the forms and the limits that Apia's checks apply to a text.
`scripts/prose-check` and SNIP4008_OneSentenceComment check them in the build.

## Working on a change

- Write a rule of Apia here and in `CLAUDE.md`. A rule for every repo goes to the Home repo, and its analyzer to
  Snippers.

## Analyzers

`Snippers.Harsh` runs on every project of the solution and checks the general rules, SNIP1001 to SNIP5002. Each rule has
a page with its reason, an example and its severity:
[docs/rules](https://github.com/Meerownymous/Snippers/tree/main/docs/rules).

The id of a rule ends in its name, as in Snippers.

`Apia.Snippers` contains the rules for the terms of queries and warps. It runs on every project of the solution except
itself. An app installs it as `Apia.Snippers.Harsh`, which fails the build, or as `Apia.Snippers.Tolerant`, which warns.
If the Apia package contained them, an update could turn a green build red. `scripts/package-check` proves each rule in
both packages.

| ID | Build | Rule |
| --- | --- | --- |
| [APIA6001_ForeignTerms](rules/APIA6001_ForeignTerms.md) | fails | A query is made of terms that are a record named `Terms`, nested in that query, or it names itself. |
| [APIA6002_WarpTerms](rules/APIA6002_WarpTerms.md) | fails | A warp is made for the `Terms` of a query of its own kind and result, or for its `NoTerms`; only an abstract warp leaves them open as a type parameter. |
| [APIA6003_UnhandedTerms](rules/APIA6003_UnhandedTerms.md) | fails | A query that declares `Terms` is made of a termed query of them. |

`Apia.Modelling` ships with the Apia package. It runs on every project here except the analyzers and their tests
([ADR-0062](adr/0062-the-package-warns-of-a-hot-entity.md)).

| ID | Build | Rule |
| --- | --- | --- |
| APIA7001_AccumulatingMember | warns | A saved entity gets no number and no collection made from its own old value. |
| APIA7002_UnreadCommit | warns | The outcome of a commit is read. |
| APIA7003_WarpRecall | warns | A warp leaves its recall unused and reads by a statement within the scopes, or says beside a suppression why it needs the recall. |

### Exceptions to Snippers

`.editorconfig` lists what a rule allows everywhere or in a whole project:

| Rule | What is allowed | Why |
| --- | --- | --- |
| [SNIP4001_InterfaceNoun](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP4001_InterfaceNoun.md) | the classes of `ICondition`, `IFact`, `IUseCase`, `ICraft` and `IEffect` | A condition and a fact are named after what they state, a use case after what it does, and a step of Eluvion after its result. |

An exception for a single place needs a pragma, and this table gives the reason:

| Rule | What is allowed | Why |
| --- | --- | --- |
| [SNIP1008_EmptyObject](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1008_EmptyObject.md) | `NoTerms` | The query it names sets its terms apart from those of every other query. |
| [SNIP1002_InterfaceCount](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1002_InterfaceCount.md) | an operation of Marten that translates failures too | Marten asks the operation itself and offers no other way. The class stays at that border and does nothing else. |
| [SNIP1001_StaticClass](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1001_StaticClass.md), [SNIP1010_PublicMember](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1010_PublicMember.md) | `AssertBranch`, `AssertMemory` and `AssertRecall` in `tests/Apia.Test.Shared` | An assertion is called on its class, as in xUnit. |
| [SNIP1003_InterfaceRequired](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1003_InterfaceRequired.md), [SNIP1009_RecordBehaviour](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1009_RecordBehaviour.md), [SNIP1010_PublicMember](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1010_PublicMember.md) | the results in `tests/Apia.Tests/Foreign` | Each one stands for a result of an app without Snippers. It is not a model for our code. |
| [SNIP1016_NullLiteral](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1016_NullLiteral.md) | `NullFallback` | A third-party API returns null, and only this class takes it: [Null](#null). |
| [SNIP1026_NullableSignature](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1026_NullableSignature.md) | `NullFallback` and `NoNull` | A third-party API returns null, and only these two take it: [Null](#null). |
| [SNIP1021_Cast](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1021_Cast.md) | the object that `StickyObjectSource` keeps under its type, and the scope that `EntityScopes` has itself and returns as the type asked for | C# can't tie the key of a map to its value, or an interface for any entity to one entity. Both classes are sources for any type by design. Scopes are created for each request, and a map in each of them made asking for a scope 28 % slower. |
| [SNIP1022_ClassQuestion](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1022_ClassQuestion.md) | an object made for one entity behind an interface that is open to any entity | Only the type links the two. |
| [SNIP1021_Cast](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1021_Cast.md) | the statement that receives a value from Marten or Roslyn | The API returns it as an object or as a base interface. |
| [SNIP1022_ClassQuestion](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1022_ClassQuestion.md) | a value that .NET, Marten or an expression gives us as an object | Only its class tells us what it is. |
| [SNIP1021_Cast](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1021_Cast.md), [SNIP1022_ClassQuestion](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1022_ClassQuestion.md) | the values that `ReadableValues` writes | It writes values of any class by design. |
| [SNIP1022_ClassQuestion](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1022_ClassQuestion.md) | the terms of a query and its warp, and the class of a query in `WarpedMemory` | A query meets every warp by design, and the warp of a class of queries reads the same entities. |
| [SNIP1022_ClassQuestion](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1022_ClassQuestion.md) | the scope that a blob takes from its details, in `JoinedScopes` | `IScopes` returns both as an `IScope<T>`, which doesn't say where it comes from. Only its class shows whether it is the scope of the details or a given one. |
| [SNIP1022_ClassQuestion](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1022_ClassQuestion.md) | the class of a document, in `DirectUpsertOperation` | Marten stores it with each document, and a store is open to any entity. |
| [SNIP1025_InstantiatingSmart](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1025_InstantiatingSmart.md) | the extension methods of `OutcomeSmarts` and `CommitSmarts` | They return a `Task`, and none of our classes is one. |
| [SNIP1025_InstantiatingSmart](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1025_InstantiatingSmart.md) | `CommitOr` and `SaveBlob` in `BranchSmarts`, `EntityOr` in `EntitySmarts`, `SentContent` in `Apia.S3` and `Apia.Azure` | They return a `Task`, and none of our classes is one. |
| [SNIP1025_InstantiatingSmart](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1025_InstantiatingSmart.md) | the extension methods that add a feature to a blueprint, such as `.SeldomWritten()` | They return an `EntityBlueprint`, so that you can chain the next one. |
| [SNIP1030_MutableState](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1030_MutableState.md) | the refusals in `BatchCommittingTransformOperation` | Marten reports its refusals after the operation is built. |
| [SNIP1030_MutableState](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP1030_MutableState.md) | `BlobBranch`, `RememberingBranch` and `RotatedRevisionIds` | Each keeps what a later call depends on: whether a read has ended, what is remembered since the last write, and whose turn it is. |
