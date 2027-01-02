# Apia

The general rules live in the maintainer's Home repo, which is private.

- `AGENTS.md`: the language we talk and write in.
- `docs/naming.md`: every name.
- `docs/csharp-design.md`: objects, interfaces, null, composition, flow, layout and tests.
- `docs/csharp-stack.md`: the libraries of an app, its use cases and its folders.
- `docs/writing.md`: every text, from a doc comment to a pull request.
- `docs/workflow.md`: how we work on a change, from the first question to the push.
- `docs/dotnet-sandbox.md`: building and testing .NET in the agent sandbox.

`Snippers.Harsh` checks these rules in the build, and https://github.com/Meerownymous/Snippers has a page for each one
in `docs/rules`. `.editorconfig` lists the exceptions that Apia allows, and `docs/design-rules.md` gives the reasons.

This file only contains what Apia adds to those rules or does differently, under the same headings.
`docs/design-rules.md` says the same for a public reader, and adds the table of analyzers. If you change a rule here,
change it in that file too.

Read all of this file, `docs/writing.md` and `GLOSSARY.md` before you write the first text or the first line of code.

## Objects

- In a type argument, use the interface of a class of our code (SNIP1019_ClassArgument): `IBlob<Poster>` instead of `AsBlob<Poster>`.
- A branch and the parts it stages through, such as `KeyedStaging` and `LocationNotingContents`, add to their collections after construction (docs/adr/0034). They are the exception to the Home rule that nothing changes after it is built.

### Types are settled at compile time

- Cast only where a third-party API gives us an object or a base interface, in the statement that receives it. A source that is designed for any type may cast too: `StickyObjectSource`, `EntityScopes`, `ReadableValueBytes`.
- Ask `EntityMembers` or `IsEntityMember` which member an expression names, and `ExceptionChain` for the inner exceptions of a failure. Only `PostgresCommit` walks through an `AggregateException` itself.
- SNIP1022_ClassQuestion doesn't apply where a platform tells things apart only by their class, or where an interface or a map serves every entity. It also allows a type pattern that names a case on the `Value` of a `OneOf`: `is { Value: Stale stale }`.

### Interfaces

- `src/Apia` contains only interfaces that every backend shares. What only one backend needs stays in the project of that backend.

### Null

- Pass what a third-party API returns through `NullFallback`, which uses the value or the fallback, or through `NoNull`, which uses the value or throws. Only `NullFallback` compares with null, and only these two take a `?` (SNIP1016_NullLiteral, SNIP1026_NullableSignature).
- For something that may be missing, use an array that may be empty, `Func<T, object[]>`, or a `OneOf` if the caller has to handle it. A signature never has a `?` (SNIP1026_NullableSignature).
- An entity of an app may still have a `?`, and Apia stores it. `Booking` and `MeasuredPicture` in the tests check this.

### Outcomes

- An expected outcome that the code can't settle itself is a value in the return type, up to the edge of the app. The edge answers it, as an endpoint makes a status of it.
- An exception only reports what the caller can't expect, such as a lost connection or a broken promise of the code.
- Name the answer where you ask: `branch.CommitOr(new Conflict(…))`, `entities.EntityOr(id, new NoSuchPost(id))`.
- `memory.Commit(async branch => …)` and `memory.CommitOr(async branch => …, answer)` run a block on a new branch and commit it. APIA7002_UnreadCommit warns if nothing reads the outcome of a commit.

## Names

- The pillars of the library are pictures that tell its story: Memory, Recall, Blueprint, Branch, Warp. The names around a pillar use its picture: a memory memorizes, a blueprint imprints, a warp bypasses.
- Never give a folder in `src` the name of a .NET type. Its namespace would hide the type: `Apia.Assembly` hides `System.Reflection.Assembly`.
- SNIP4001 to SNIP4010 check the naming rules of the Home repo in the build.
- Name a condition and a fact after what they state, a use case after what it does, a step of Eluvion after its result, and a scalar after its value. `.editorconfig` lists `ICondition`, `IFact`, `IUseCase`, `ICraft`, `IEffect` and `IScalar` for SNIP4001_InterfaceNoun, so their classes have no noun in their names.

### Words

Besides `given` and `inner`, Apia has four fixed adjectives. staged: waiting to be written. stored: written, and there for everyone. saved, removed: passed on to be written, to be deleted.

Its decorators use these verbs. Noting: writing down what passes through, into the object it is given. Staging: getting changes ready to be written. Verifying: letting through what is valid, throwing for the rest. Filtering: letting through what matches, dropping the rest. Resolving: replacing a placeholder with its value. TurnTaking: running while it has a turn of a guard. Remembering: giving the same answer again as before. Forbidding: answering that it is not allowed. Belonging: planted along with the entity it belongs to.

## Composition

### Decorate and compose

- A smart returns a new object of the class that it is named after (SNIP1025_InstantiatingSmart). It leaves out what its object already says: `blob.Mapped(…)` makes a `MappedBlob`. A new smart goes below its class, in the same file and in a `partial` extension class. The smarts that return a `Task` run what they extend: `OutcomeSmarts`, `CommitSmarts`, `CommitOr`, `EntityOr`, `SaveBlob` and `SentContent`. A smart of a feature returns the blueprint, so that you can chain the next one.
- If a memory does more for an entity than store it, that is a feature of the entity's blueprint (`IFeature`): `BlobFeature`, `SeldomWrittenFeature`. If a memory needs a new option, check whether it can be a feature before you add a constructor parameter.
- A feature has a smart that adds it to the blueprint of its entity: `.SeldomWritten()`, `.WithBlobs()`. The constructor keeps its array of features as well.
- Blueprints and features only set up a memory: they decorate its stores and the memory itself, and answer nothing at run time. The decorated store does the work at run time: the store of a seldom written entity counts its own commits.
- If a second project would need the same decorator, scope or test fixture, write it only once: in the library or in `tests/Apia.Test.Shared`: `CommitDelayingMemorizing`, `OwnerScopes`, `ChangeForbiddingScopes`, `Apia.Test.Shared.Backends`. A project keeps what belongs to its own domain.

### Envelope

- If an interface has a generic member, as `IRecall` and `IStores` do, a class implements it directly. SNIP1020_Envelope checks in the build that every other class wears the envelope.
- If the same rule applies to reading, saving and removing, the scopes of an entity state it once, as an expression:
  `ScopesEnvelope(new EntityScopes<Post>(post => post.AuthorId == authorId))`.
- A bundle lists its scopes flat, and the first one that covers an entity decides:
  `ScopesEnvelope(new AuthorScopes(userId), new CommenterScopes(userId))`.
- `IGuard` has a class that takes a lambda, so every other guard wears the envelope: `GuardEnvelope(new LambdaGuard(async work => …))`. On a path that every read takes, the lambdas don't wrap the work: `LambdaPairGuard`.

### A shared parameter becomes a decorator

- `WarpedMemory` takes the warps and wraps the finished composition.
- A memory scopes itself with `memory.Scoped(scopes)`, and takes its warps along. `ScopedMemory` is for a memory that gets its own warps. Never put a `WarpedMemory` around a scoped memory: its warps read past the scopes.

## One composition for every backend

- The memory of every backend is composed of `AsMemory`, `AsRecall` and `StoreMemorizing`, with an `ImprintedMemory` around them. A backend provides its stores, its commit and the contents of its blobs.

## Query

- A query is a class that wears AggregateQueryEnvelope or ProjectionQueryEnvelope, and its name ends in `Query`.
- A warp's name ends in `Warp`: GivenPostCountWarp.
- A query keeps the values it asks with private. If a warp answers the query, the values are a record named `Terms`, nested in the query. The query passes them to the TermedAggregateQuery or TermedProjectionQuery it is made of: `tests/Apia.Tests/Query/LatestPostsQuery.cs`. A query without a warp needs no terms and stays a lambda.
- If a warp answers a query that asks with no values, the query names itself: `new UntermedAggregateQuery<AllPostsQuery, Post>(recall => …)`. Its warp is made for `NoTerms<AllPostsQuery>`. A warp wears AggregateWarpEnvelope or ProjectionWarpEnvelope, made for the `Terms` of its query. It names those `Terms`, and only an abstract warp leaves them open as a type parameter. If it reads an entity without its recall, it always narrows it by the scopes it gets: `new IsInScope<Post>(scopes)`, or `new ScopedPostgresRows<Post>(documents, scopes)` in SQL (docs/adr/0081). A warp that needs its recall suppresses APIA7003_WarpRecall and says why beside it. APIA6001_ForeignTerms to APIA6003_UnhandedTerms and APIA7003_WarpRecall check this in the build.
- A count is a `CountQuery`, and the newest entity of each key is a `NewestByKeyQuery`. An app writes no warp for them, and only their terms are declared outside the query (docs/adr/0082).

## Application

### Use case

`examples/Timelines/UseCases/Posts/Tagging/PostTagging.cs` shows one.

- A use case that only reads takes the `IRecall` of the memory. One that writes takes its `IMemorizing` and reads through its branch. Otherwise the commit can't protect the decision.
- A use case packs internal data anew: no wish and no outcome contains an entity, a record inside one or its id type. An enum may pass.
- The outcome is nested in its use case like the `Wish`, with only the values the caller needs: `TimelineCreation.Created`. A single value, such as a count, goes out as it is.
- If the caller needs no value, the outcome is `Done` of Replycate, as in `PostTagging`.
- A use case has at most these two nested types. A part of one sits inside it: `PostsByTimeline.LabelledPost.ShownPost`.
- Every refusal has a file of its own beside the use cases, which may share it: `NoSuchPost`.
- `UseCaseEnvelope` gives a use case the `IAnswer` that it states its requirements with.
- Save a like as a `Like` instead of `post with { Likes = post.Likes + 1 }`. APIA7001_AccumulatingMember warns about the second form (docs/adr/0062).
- `examples/SocialNetwork/UseCases/ContextScopes.cs` shows the scopes of a bounded context.
- `OwnedUseCase` runs a use case in a memory scoped to the person who wishes it. One `OwnerScopes` per entity names the owner.
- If several use cases share a step, it is a use case of its own, such as `UnshownBlobDeletion` (SNIP1040_CopiedBody).
- `Stale` stays inside a use case, because it names entities with their ids. The use case returns a refusal instead. Its text says what happened and contains nothing stored. Take it from Replycate if one fits, such as `Conflict`.
- If the commit of a use case is stale, its caller gets that refusal. Without Eluvion, a caller that wants a new decision wraps the whole use case in a decorator, which runs it once more on a new branch with new scopes: `RetryingWhen` in `examples/ResourcePlanning`. With Eluvion, a use case repeats its own chain: `.RetriedOn(new Any<Conflict>(), attempts: 2)` in `examples/Timelines.Eluvion`. Never repeat a use case that reads a stream, such as an upload, because the second run finds it empty.

### Storage

- An app only saves, reads and deletes. How data gets to the storage, such as an upload, stays behind Apia (docs/adr/0091). A piece of raw data is saved like a whole blob, as `PartialContent`.

### Reading

- `EntitySmarts` gives you the entities of a branch and of a memory in the same way: `branch.Entities<Post>()` is an `EntitiesOfBranch<Post>`.
- Ask a branch or a memory for an aggregate query: `branch.Aggregate(new TagsByPostsQuery(postIds))` is an `AggregateOfBranch`. Ask a recall for a projection: `branch.Recall().Projection(…)`.

### Eluvion

- Write a use case with Eluvion through the steps of `Apia.Eluvion`, such as `InBranch` and `CommittedBranch`. Of the projects in `src`, only that one references Eluvion, because Apia also serves use cases without it.
- `examples/Timelines.Eluvion` and `examples/SocialNetwork.Eluvion` contain only use cases and their steps. They take the entities, queries and blueprint from the example without Eluvion, and their tests are in the folder `Eluvion` of its test project.
- `CommittedBranch` answers `Done`, or the `Conflict` that the use case gives it if the commit is stale: `.Craft(new CommittedBranch(branch, new Conflict("The post changed in the meantime.")))`. The value before it is a class, because a struct doesn't compile there.
- `CommittedBranch<T>` answers the value instead, for a use case with a result of its own, such as an id.
- If the use case has other refusals, `CraftOrElse` puts the `Conflict` beside them: `.CraftOrElse(new CommittedBranch(branch, new Conflict("The post changed in the meantime.")), (_, conflict) => conflict)`.

### Folders

- The examples keep their entity folders under `UseCases`.
- The examples keep their blueprint in `Memory`. What only one backend uses goes into a subfolder for that backend:
  `Memory/Postgres`.
- The name of an entity's identity ends in `Identity`.
- Name a use case that changes something after what it does, with the entity first: TimelineCreation. Name one that reads after what it returns and by what it finds it: PostsByTimeline.

## Tests

- A test commits with `AssertBranch.Commits` or `AssertMemory.Commits`, and reads one entity with `Finds` of `AssertMemory`, `AssertRecall` or `AssertBranch`. They fail with the names of what changed or is missing.
- The whole suite runs against a real Postgres, and no test is skipped.
- If a suite checks that a surface keeps its promises, name it after what it checks.
- An entity made for tests goes into `Entities`.

### Scenario

- A test starts from entities planted into the memory, and runs only the use case it tests.
- Pass what belongs to an entity to its `PlantableEntity` as `IBelonging<T>`, with a name that begins with Belonging: BelongingTags. A `Scenario` plants several of them as one, and a situation that comes up often is a class wearing `PlantableEnvelope`: `examples/Timelines.Tests/Scenarios`.

## Code shape

### Flow

- An iterator has a `yield return` at each place its elements come from. When we joined two streams in one `yield return`, each element got its own stream, and the read cost a tenth more (docs/adr/0041).
- `OutcomeSmarts` chains calls on a result that is still on its way, so an expression only needs one await: `await recall.Entities<Post>().Entity(id).Match(…)`.
- Write out a union once, where you declare it. If its case is an interface, write it out once more with `FromT0`, because C# doesn't convert an interface to a union by itself: `EntityScopes.Scope<T>`.
- If Match can't infer its result, use a conditional instead: `await branch.Commit() is { Value: Stale } ? new Conflict("The post changed in the meantime.") : new Done()`.
- SNIP3002_SingleUseLocal warns about a local that is read only once. Its page lists where such a local is fine.

### Layout

SNIP2001 to SNIP2008 check the layout in every file, tests and examples included. Their pages show each detail.

## Prose

`docs/writing.md` contains the forms and the limits that Apia's checks apply to a text, and what Apia adds to the Home rules. `scripts/prose-check` and SNIP4008_OneSentenceComment check them in the build.

Every comment in code, checked again before each commit:

1. None if name and signature say it all and the build does not demand one.
2. What the object does by itself, seen from outside. Never how it works inside, where it is used, who calls it or what it is good for.
3. As short as it gets. Fragments are fine, concise beats grammar: "Branch that remembers each entity read by id."
4. Nothing a reader expects anyway: "store the text", without "and give it back unchanged".
5. Clear to a new developer without the code. One statement, no semicolon, words of `GLOSSARY.md` or everyday words.

## Working on a change

- Write a rule of Apia here and in `docs/design-rules.md`. A rule for every repo goes to the Home repo, and its analyzer to Snippers. The id of a rule ends in its name: `APIA7003_WarpRecall` is `WarpRecallRule`. A rule of `Apia.Snippers` also has a page in `docs/rules` and a breach in `tests/Apia.Canary`.
- The External Memory Pattern as the user describes it is the target, and the code is still behind it. If the two differ, report it as a gap in the code.
- Apia is in alpha and no production database uses it, so a change takes the better stored format without a migration.
- You may start and stop Apia's Postgres without asking, and the same goes for its builds and its tests.

## Agent skills

### Issue tracker

Issues live as GitHub issues in `Meerownymous/Apia`, managed with the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

The five standard triage roles are used word for word as labels. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

### Verifying an issue

All backends behave the same for a use case. Every change has to keep that true, and it is never deferred. An issue is
done when no observable difference is left and the whole suite ran on a real Postgres. A measurement must have
decided the design, and the new tests must have failed with the old code. See `docs/agents/verifying-an-issue.md`.

### Build and test

Build single-node and without restore: `dotnet build Apia.sln --no-restore /nodeReuse:false /m:1`. `dotnet test` runs from the Terminal panel, outside the sandbox. See `docs/agents/build-and-test.md` and the Home repo's `docs/dotnet-sandbox.md`.

### Performance review

The `performance-review` skill lives in the Home repo. `docs/agents/performance-review.md` is Apia's profile for it: every structural change is measured on Ram, File and Postgres, by a throwaway `LoadHarness` in `tests/Apia.Tests`.

### Naming review

The `naming-review` skill lives in the Home repo. It reviews the names of a codebase, including their doc comments.

### Change-cost experiment

A separate repository measures how many tokens a change costs with Apia and with EF Core. See `docs/agents/change-cost-experiment.md`.
