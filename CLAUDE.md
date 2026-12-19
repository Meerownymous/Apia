# Apia

The general rules live in the Home repo, which is private: `~/Documents/Coding/Home`.

- `AGENTS.md`: the language we talk and write in.
- `docs/naming.md`: every name.
- `docs/csharp-design.md`: objects, interfaces, null, composition, flow, layout and tests.
- `docs/csharp-stack.md`: the libraries of an app, its use cases and its folders.
- `docs/writing.md`: every text, from a doc comment to a pull request.
- `docs/workflow.md`: how we work on a change, from the first question to the push.
- `docs/dotnet-sandbox.md`: building and testing .NET in the agent sandbox.

This file names only what Apia adds to those rules or does differently, under their headings.
`docs/design-rules.md` states the same for a public reader, with the table of analyzers. A change to a rule here
changes that file too.

Read this file, `docs/writing.md` and `GLOSSARY.md` whole before the first text or the first line of code.

## Objects

- APIA1019 holds a type argument to an interface or a record. A class of the code is named by its interface: `IBlob<Poster>` where `AsBlob<Poster>` stood.
- A branch and the parts it stages through, such as `KeyedStaging` and `LocationNotingContents`, add to their collections after construction (docs/adr/0034). They are the exception to the Home rule that nothing changes after it is built.

### Interfaces

- `src/Apia` holds only interfaces that every backend shares. What one backend needs stays in its project.
- APIA1002 counts every interface a class declares, the contracts of .NET included. Only the `IEquatable` that the compiler gives a record passes.

### Null

- The statement at the border stands behind `#pragma warning disable APIA1016`, and a comment above names the API.
- Whoever leaves the refusal to an exception takes `branch.CommitOrThrow()` or `entities.EntityOrThrow(id)`.
- `memory.Commit(async branch => …)` and `memory.CommitOrThrow(…)` run a block on a new branch and commit it. APIA7002 warns of a commit whose outcome nothing reads.

## Names

- The pillars of the library are pictures and carry its story: Memory, Recall, Blueprint, Branch, Warp. Each lends its picture to the names around it: a memory memorizes, a blueprint imprints, a warp bypasses.
- APIA4001 holds a class to the noun of its interface, and APIA4002 holds capitals to constants alone.
- APIA4003 and APIA4004 hold doc comments and names to leaving out the word type.
- APIA4005 holds a function handed over to XasY, and APIA4006 a method to the participle.
- APIA4007 turns down Handler, Producer and Factory. APIA4009 warns of a name of more than four words.

### Words

Beside `given` and `inner`, Apia has four standing adjectives. staged: waiting to be written. stored: written, and there for everyone. saved, removed: handed over to be written, to be deleted.

Its decorators take these verbs. Noting: writing down what passes, into what it is given. Staging: laying changes ready to be written. Verifying: letting pass what holds, throwing at the rest. Filtering: letting pass what holds, dropping the rest. Resolving: putting the value in place of what stands for it. TurnTaking: running while it holds a turn of a guard. Remembering: answering again with what it answered before. Forbidding: answering that it is not allowed. Belonging: planted along with the entity it belongs to.

## Composition

### Decorate and compose

- A smart wraps. `OutcomeSmarts` alone awaits what it extends and passes one call on.
- What a memory does for one entity beyond storing it is a feature of that entity's blueprint (`IFeature`): `BlobFeature`, `SeldomWrittenFeature`. A new option of a memory looks there before it adds a constructor parameter.
- A feature has a smart that hands it to the blueprint of its entity: `.SeldomWritten()`, `.WithBlobs(contents)`. The array of features in the constructor stays beside it.
- A blueprint and a feature set a memory up: they decorate its stores and its memory, and answer nothing at run time. What runs is the work of the store they decorate: the store of a seldom written entity counts its own commits.
- A decorator, a scope or a test fixture that a second project would write again stands once, in the library or in `tests/Apia.Test.Shared`: `CommitDelayingMemorizing`, `OwnerScopes`, `ChangeForbiddingScopes`, `Apia.Test.Shared.Backends`. A project keeps what speaks its own domain.

### Envelope

- A class whose interface has a generic member, such as `IRecall` or `IStores`, implements it by itself (docs/adr/0058). APIA1020 holds the build to the envelope.
- The scopes of an entity state their rule once, as an expression, where it holds for reading, saving and removing:
  `ScopesEnvelope(new EntityScopes<Post>(post => post.AuthorId == authorId))`.
- A bundle lists its scopes flat, and the first that covers an entity decides:
  `ScopesEnvelope(new AuthorScopes(userId), new CommenterScopes(userId))`.
- `IGuard` has a class that takes the lambda, so every other guard wears the envelope: `GuardEnvelope(new LambdaGuard(async work => …))`. On a path every read takes, the lambda leaves the work unwrapped: `LambdaPairGuard`.

### A shared parameter becomes a decorator

- `WarpedMemory` takes the warps and stands around the finished composition.
- A memory is scoped by itself, `memory.Scoped(scopes)`, and takes its warps along. `ScopedMemory` is for a memory that is handed warps of its own (docs/adr/0051).

## One composition for every backend

- The memory of every backend is composed of `AsMemory`, `AsRecall` and `StoreMemorizing`, with an `ImprintedMemory` around them. A backend brings its stores and its commit.

## Query

- A query is a class that wears AggregateQueryEnvelope or ProjectionQueryEnvelope, and its name ends in `Query`.
- A warp's name ends in `Warp`: GivenPostCountWarp.
- A query keeps the values it asks with private. A query that a warp answers hands them as a record named `Terms`, nested in the query. It hands them to the TermedAggregateQuery or TermedProjectionQuery it is made of: `tests/Apia.Tests/Query/LatestPostsQuery.cs`. A query without a warp needs no terms and stays a lambda.
- A query that a warp answers and that asks with no values hands an empty `Terms`. A warp wears AggregateWarpEnvelope or ProjectionWarpEnvelope, made for the `Terms` of its query. It names those `Terms`; only an abstract warp leaves them open as a type parameter. It narrows every entity it reads past its recall by the scopes it is handed: `new IsInScope<Post>(scopes)`. APIA6001 to APIA6003 hold the build to this.

## Application

### Use case

`examples/Timelines/UseCases/Posts/Tagging/PostTagging.cs` shows one.

- `UseCaseEnvelope` hands a use case the `IAnswer` it states its requirements with.
- A like is a `Like`, where `post with { Likes = post.Likes + 1 }` stood. APIA7001 warns of the latter (docs/adr/0062).
- `examples/SocialNetwork/UseCases/ContextScopes.cs` shows the scopes of a bounded context.
- `OwnedUseCase` runs a use case in a memory scoped to the person who wishes it. One `OwnerScopes` per entity names the owner.
- A step that several use cases take is a private method in each.
- A use case whose commit goes stale runs once more, decided afresh on a fresh branch with fresh scopes, and answers as that run does. A second stale commit answers the refusal. A decorator around the whole run does it: `memory.ScopedUseCase(…).RetryingOnStale()`.

### Reading

- `EntitySmarts` gives the entities of a branch and of a memory the same way: `branch.Entities<Post>()` is a `BranchEntities<Post>`.
- An aggregate query is asked of a branch or a memory: `branch.Aggregate(new TagsByPostsQuery(postIds))` is a `BranchAggregate`. A projection is asked of a recall: `branch.Recall().Projection(…)`.

### Folders

- The examples keep their entity folders under `UseCases`.
- An entity's identity has a name that ends in `Identity`.
- A use case that changes something is named for what it does, the entity first: TimelineCreation. One that reads is named for what it hands back and by what: PostsByTimeline.

## Tests

- The whole suite runs against a real Postgres, with nothing skipped.
- A suite that holds a surface to its promises is named for what it holds to.
- A `Verify` method of the Roslyn testing packages is an assertion (APIA5002).
- An entity made for tests stands in `Entities`.

### Scenario

- A test starts from entities planted into the memory, and runs only the use case it tests.
- What belongs to an entity is handed to its `Seed` as `IBelonging<T>`, whose name begins with Belonging: BelongingTags. A `Scenario` plants several seeds as one, and a situation that comes up often is a class wearing `PlantableEnvelope`: `examples/Timelines.Tests/Scenarios`.

## Code shape

### Flow

- An iterator yields where its elements come from. Joining two streams in one `yield return` made a stream for each element and cost a tenth more (docs/adr/0041).
- `OutcomeSmarts` chains what is still on its way, so an expression keeps its one await: `await recall.Entities<Post>().Entity(id).Match(…)`.
- Where Match cannot infer its result, a conditional takes its place: `await branch.Commit() is { Value: Stale stale } ? stale : tag`. Apia keeps this type pattern, which the Home rule on types settled at compile time turns down.
- APIA3002 warns of a local that is read once. A local stays where its value cannot stand where it is read: in a lambda, a loop, a `try` or a `lock`. It also stays behind a step it would overtake, converted by its declared type, or awaited where another await stands.

### Layout

The analyzers APIA2001 to APIA2006 check the layout in every file, tests and examples included. They add three details to the Home layout:

- A `)` that begins a line stands behind at most the other closing signs of the same level.
- A further call of a broken chain may follow the closing line, in place of a line of its own.
- A broken conditional whose condition is a broken chain sets `?` and `:` two levels deeper.

## Prose

`docs/writing.md` holds the forms and the limits that Apia's checks hold a text to, and what Apia adds to the Home rules. `scripts/prose-check` and APIA4008 hold the build to it.

## Working on a change

- A rule of Apia is written here and in `docs/design-rules.md`. A rule for every repo goes to the Home repo.
- The External Memory Pattern as the user tells it is the target, and the code lags behind it. Where the two differ, a report names a gap in the code.
- Apia is in alpha and runs in no production database, so a change takes the better stored format without a migration.
- Apia's Postgres stays free to start and stop, as its builds and its tests do.

## Agent skills

### Issue tracker

Issues live as GitHub issues in `Meerownymous/Apia`, managed with the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

The five canonical triage roles, used verbatim as label strings. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

### Verifying an issue

Backends behave the same for a use case, and that is carried in every change, never deferred. An issue is
done when every observable difference is closed and a real Postgres ran the whole suite. A measurement
picked the design, and the new tests failed against the old code. See `docs/agents/verifying-an-issue.md`.

### Build and test

Build single-node and without restore: `dotnet build Apia.sln --no-restore /nodeReuse:false /m:1`. `dotnet test` runs from the Terminal panel, outside the sandbox. See `docs/agents/build-and-test.md` and the Home repo's `docs/dotnet-sandbox.md`.

### Performance review

The `performance-review` skill lives in the Home repo. `docs/agents/performance-review.md` is Apia's profile for it: every structural change is measured on Ram, File and Postgres, by a throwaway `LoadHarness` in `tests/Apia.Tests`.

### Naming review

The `naming-review` skill lives in the Home repo. It reviews the names of a codebase, their doc comments included.

### Change-cost experiment

The token cost of a change, Apia against EF Core, is measured in a repository of its own. See `docs/agents/change-cost-experiment.md`.
