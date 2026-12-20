# Design rules

The general rules of this repo live in the Home repo of its maintainer, which is private. Its files are `naming.md`,
`csharp-design.md`, `csharp-stack.md`, `writing.md` and `workflow.md`. This file keeps what Apia adds to them or does
differently. [Analyzers](#analyzers) lists every rule the build checks, so a failing build names its rule here.

`CLAUDE.md` states the same rules under the same headings for agents, so a change to a rule changes both files.

## Objects

- A type argument is an interface or a record. A class of the code, abstract or not, is named by the interface it
  implements: `IEntities<IBlob<Poster>>`, where `AsBlob<Poster>` stood. The classes of packages and of the SDK pass.
- A branch and the parts it stages through, such as `KeyedStaging` and `LocationNotingContents`, add to their
  collections after construction ([ADR-0034](adr/0034-several-tasks-may-use-one-branch-at-once.md)). They are the
  exception to the Home rule that nothing changes after it is built.

### Interfaces

- `src/Apia` holds only interfaces that every backend shares. What one backend needs stays in its project.
- APIA1002 counts every interface a class declares, the contracts of .NET included. Only the `IEquatable` that the
  compiler gives a record passes.

### Null

- Null stays at the border of a third-party API, and is replaced there at once. The border is marked by
  `#pragma warning disable APIA1016` around the one statement that touches it, and a comment above names the API:
  `ShownValuesIdentity.IsAbsent`.
- Whoever leaves the refusal to an exception takes `branch.CommitOrThrow()` or `entities.EntityOrThrow(id)`.
- `memory.Commit(async branch => …)` and `memory.CommitOrThrow(…)` run a block on a new branch and commit it.
  APIA7002 warns of a commit whose outcome nothing reads.

## Names

- The pillars of the library are pictures and carry its story: `Memory`, `Recall`, `Blueprint`, `Branch`, `Warp`. Each
  lends its picture to the names around it: a memory memorizes, a blueprint imprints, a warp bypasses.
- A participle names its doer by the verb, which belongs to one pillar alone: blueprints imprint, warps warp, scopes
  scope. So `ImprintedMemory` stands beside `WarpedMemory` and `ScopedMemory`.
- APIA4001 to APIA4009 hold the build to the names. [Analyzers](#analyzers) says what each one asks.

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

- A smart wraps. `OutcomeSmarts` alone awaits what it extends and passes one call on.
- What a memory does for one entity beyond storing it is a feature of that entity's blueprint (`IFeature`):
  `BlobFeature`, `SeldomWrittenFeature`. A new option of a memory looks there before it adds a constructor parameter.
- A feature has a smart that hands it to the blueprint of its entity: `.SeldomWritten()`, `.WithBlobs(contents)`. The
  array of features in the constructor stays beside it.
- A blueprint and a feature set a memory up: they decorate its stores and its memory, and answer nothing at run time.
  What runs is the work of the store they decorate: the store of a seldom written entity counts its own commits.
- A decorator, a scope or a test fixture that a second project would write again stands once, in the library or in
  `tests/Apia.Test.Shared`: `CommitDelayingMemorizing`, `OwnerScopes`, `ChangeForbiddingScopes`, and the fresh memories
  of every backend in `Apia.Test.Shared.Backends`. A project keeps what speaks its own domain.

### Envelope

- A lambda states no generic member. So a class whose interface has one, such as `IRecall` or `IStores`, implements it
  by itself ([ADR-0058](adr/0058-a-class-wears-the-envelope-of-its-interface.md)). APIA1020 holds the build to the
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
    blueprint.Memory(            // adds what the features of the entities bring
        identitiesAsMemory(blueprint.Identities())
    )
)
```

- `ScopedMemory` lays `WarpedMemory` around what its scopes let through
  ([ADR-0037](adr/0037-warps-stand-around-a-memory.md)).
- A memory is scoped by itself, `memory.Scoped(scopes)`, and takes its warps along. `ScopedMemory` is for a memory that
  is handed warps of its own ([ADR-0051](adr/0051-a-memory-scopes-itself-and-takes-its-warps-along.md)).

## One composition for every backend

The memory of every backend is composed of the same shared parts. A backend brings its stores and its commit:

```csharp
new AsMemory(
    new AsRecall(
        new AllStoredEntities(stores)
    ),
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
- A warp's name ends in `Warp`: `GivenPostCountWarp`.
- A query keeps the values it asks with private. A query that a warp answers hands them as a record named `Terms`,
  nested in the query. It hands them to the `TermedAggregateQuery` or `TermedProjectionQuery` it is made of:
  `tests/Apia.Tests/Query/LatestPostsQuery.cs`. A query without a warp needs no terms and stays a lambda.
- A query that a warp answers and that asks with no values hands an empty `Terms`: `AllPostsQuery`.
- A warp wears `AggregateWarpEnvelope` or `ProjectionWarpEnvelope`, made for the `Terms` of its query:
  `NarrowFirstPostsWarp`, `GivenAllPostsWarp`. It names those `Terms`; only an abstract warp leaves them open as a
  type parameter.
- A warp narrows every entity it reads past its recall by the scopes it is handed: `new IsInScope<Post>(scopes)`. Its
  results are included, ahead of any limit. Where it asks for an entity whose scope states no condition, the query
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
  `memory.ScopedUseCase(…).RetryingOnStale()` in `examples/ResourcePlanning`.

### Reading

- `EntitySmarts` gives the entities of a branch and of a memory the same way: `branch.Entities<Post>()` is a
  `BranchEntities<Post>`.
- An aggregate query is asked of a branch or a memory: `branch.Aggregate(new TagsByPostsQuery(postIds))` is a
  `BranchAggregate`. A projection is asked of a recall: `branch.Recall().Projection(…)`.

### Folders

- The examples keep their entity folders under `UseCases`: `examples/Timelines/UseCases`.
- An entity's identity has a name that ends in `Identity`.
- A use case that changes something is named for what it does, the entity first: `TimelineCreation`, `PostTagging`.
  One that reads is named for what it hands back and by what: `PostsByTimeline`, `TimelinesByOwner`.

## Tests

- The whole suite runs against a real Postgres, with nothing skipped.
- A suite that holds a surface to its promises is named for what it holds to.
- A `Verify` method of the Roslyn testing packages is an assertion (APIA5002).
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
- Where `Match` cannot infer its result from its cases, a conditional takes its place and is typed by its target:
  `await branch.Commit() is { Value: Stale stale } ? stale : tag`. Apia keeps this type pattern, which the Home rules
  turn down.
- A local is declared where it is read twice, or where its value cannot stand where it is read. Its value cannot stand
  there in a lambda, a loop, a `try` or a `lock`. Nor can it behind a step it would overtake, converted by its declared
  type, or awaited where another await stands. Everywhere else APIA3002 warns of it.

### Layout

The analyzers APIA2001 to APIA2006 check the layout in every file, tests and examples included. They add three details
to the Home layout:

- A `)` that begins a line stands behind at most the other closing signs of the same level.
- A further call of a broken chain may follow the closing line, in place of a line of its own.
- A broken conditional whose condition is a broken chain sets `?` and `:` two levels deeper.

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
`scripts/prose-check` and APIA4008 hold the build to it.

## Working on a change

- A rule of Apia is written here and in `CLAUDE.md`. A rule for every repo goes to the Home repo.

## Analyzers

`Apia.Rules` runs on every project, itself and its tests excepted.

| ID | Build | Rule |
| --- | --- | --- |
| APIA1001 | fails | A static class holds extension methods. |
| APIA1002 | fails | A class implements at most one interface. |
| APIA1003 | fails | A class implements an interface; a record that only carries values passes. |
| APIA1004 | fails | An interface stands alone, with no base interface. |
| APIA1005 | fails | An interface member is declared without a body. |
| APIA1006 | fails | An interface declares members. |
| APIA1007 | fails | Types and members are public or private; a primary constructor passes. |
| APIA1008 | warns | A type carries data or behaviour; the empty `Terms` of a query passes. |
| APIA1009 | warns | A record is pure data. |
| APIA1010 | fails | A public member is one an interface defines, and an interface declares no property. |
| APIA1011 | fails | A record holds values. |
| APIA1012 | fails | A class has no static field; a `const` passes. |
| APIA1013 | fails | An interface declares at most five methods. |
| APIA1014 | fails | A public type carries a doc comment; a test class passes. |
| APIA1015 | fails | A public interface member and a public extension method carry a doc comment; a class member that implements an interface member passes. |
| APIA1016 | fails | The code holds no `null` literal; a statement at the border of a third-party API passes behind `#pragma warning disable APIA1016`. |
| APIA1017 | fails | A `OneOf` is answered with `Match`, never through its `IsT`, `AsT` or `TryPickT` members. |
| APIA1018 | fails | Reflection inspects types: a call that invokes, reads, writes or instantiates through it fails. |
| APIA1019 | fails | A type argument is an interface or a record; the classes of packages and of the SDK pass ([ADR-0047](adr/0047-a-type-argument-is-an-interface-or-a-record.md)). |
| APIA1020 | fails | A class wears the envelope of its interface; where a member is generic, it passes until a class of lambdas stands beside the envelope ([ADR-0058](adr/0058-a-class-wears-the-envelope-of-its-interface.md)). |
| APIA2001 | fails | A `)` stands level with the line that opened its pair. |
| APIA2002 | warns | A broken chain gives every call behind its first step a line of its own. |
| APIA2003 | warns | A broken conditional begins a line with `?` and with `:`. |
| APIA2004 | warns | A broken expression body begins below its `=>`, and `await` stands beside the arrow. |
| APIA2005 | warns | A line holds one step. |
| APIA2006 | warns | A call follows the closing line before it. |
| APIA3001 | warns | A method, accessor, local function or lambda holds one return statement. |
| APIA3002 | warns | A local that a declaration gives a value and that is read once is written where it is read, wherever its value can stand there. |
| APIA4001 | fails | A class carries a word of its own and the noun of its interface, in the interface's number; conditions, facts, use cases and what an interface in -able describes pass. |
| APIA4002 | fails | A `const` is written in capitals, and it alone. |
| APIA4003 | fails | A doc comment speaks of the entity and leaves out the word type; a media type passes. |
| APIA4004 | fails | A name leaves out the word type; a media type and the members of an interface pass. |
| APIA4005 | fails | A function that makes one thing of another is named for both, `identitiesAsMemory`. |
| APIA4006 | fails | A method that gives back what it is handed is named for the change: `Imprinted(memory)`. |
| APIA4007 | fails | A type is not named Handler, Producer or Factory. |
| APIA4008 | fails | A doc comment is one sentence of twenty-five words at most, and says "the given" once at most. |
| APIA4009 | warns | A name holds four words at most; a test, the `Tests` of a test class and a name taken from a base or an interface pass. |
| APIA5001 | fails | A test class holds tests; a private static helper, a private nested type and a private constant pass. |
| APIA5002 | fails | A test asserts once; a helper that asserts and `Assert.Multiple` count, and an assertion that only hands its value to another one does not. |
| APIA6001 | fails | A query is made of terms that are a record named `Terms`, nested in that query. |
| APIA6002 | fails | A warp is made for the `Terms` of a query of its own kind and result; only an abstract warp leaves them open as a type parameter. |
| APIA6003 | fails | A query that declares `Terms` is made of a termed query of them. |

`Apia.Modelling` goes out with the package of Apia. It runs on every project here, the analyzers and their tests
excepted ([ADR-0062](adr/0062-the-package-warns-of-a-hot-entity.md)).

| ID | Build | Rule |
| --- | --- | --- |
| APIA7001 | warns | A saved entity gets no number and no collection made from its own old value. |
| APIA7002 | warns | The outcome of a commit is read. |
