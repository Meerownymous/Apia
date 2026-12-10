# Design Rules
The patterns with their examples, and which rule has an analyzer, stand in `docs/design-rules.md`; a change to a rule changes both files.

- No static classes
- No public static methods, ever
- No more than 5 methods per interface
- The library keeps few interfaces, because they are what a reader learns it through. Two shapes with the same member stay one interface even where they promise different things, and the classes carry the difference in their names: ProcessGuard, DirectoryGuard and SharedDirectoryGuard are all IGuard. Classes may be many.
- `src/Apia` holds only interfaces that every backend shares; what one backend needs stays in its project.
- No null, ever
- Every object carries data or behaviour. A type that signals something by its name alone is an anti-pattern (Elegant Objects): an outcome carries what it is about, as `Deleted(Guid Id)` does beside `NoSuchPost(Guid PostId)`. APIA1008 warns where a type carries neither.
- No getters
- A class's public members are the ones its interface defines, and an interface declares no property. Constructors, overrides, tests, extension methods and the values of a record pass. APIA1010 fails the build.
- No setters
- No public or internal members
- Small, composable objects
- A class declares four private fields at most; its constants and the parameters of its primary constructor stand beside them. What it holds beyond that, it composes into an object of its own.
- A constructor composes and runs no code: it stores what it is given and wraps it in new objects, and whatever needs a call, a computation or a check happens on first use. `ReadIds` defers its set, and a memory builds its parts once, on its first call.
- A helper that one class alone uses, and whose object never leaves that class, is a private type nested in it: PostTagging holds its TagIdentityFromPostAndLabel.
- classes can only have public methods which are defined by the interface they implement
- classes implement maximum of one interface
- No interface inheritance
- No default interface implementations: behaviour belongs in classes, and a silently inherited default hides a decision the implementer should state
- No internal classes, only allowed for in-class (nested) classes
- No scope hacks by populating internal members or invoking functions across classes within the library
- All interface methods are documented at the interface level
- Naming is strict: an object's name says what it IS
- An interface is named for how it behaves, never for what one caller puts it to: a shape whose members hold one entity under each id is IEntitiesById, whatever is kept there. The purpose belongs to the class, which is why LatestSaved implements it.
- Names of methods that return something are nouns, except methods returning bool: those state a fact and read as assertions (Includes, CanWrite)
- A condition is named as the fact it states about an entity, readable as an assertion: AlwaysTrue, IsInScope, HoldsByValue. A noun reads as the entities themselves.
- Names of methods that perform actions are verbs
- All classes are given a name that describes what they are/represent (result oriented)
- Names liker handler, producer, factory are to be avoided
- A class never carries its interface's name with the I dropped: the interface names a general behaviour, the class a special one, so the class name says what is special about it (StoreCommitStep over ICommitStep). AsCommitStep is the one allowed shape, for a class that does nothing but wrap.
- No public internal classes that rely on protected method call scope hacks
- internal modifiers are strictly forbidden
- protected modifiers are strictly forbidden
- Decorator pattern is favorited (composable objects)
- Something new joins the picture the library already has: a decorator of a standing interface extends it, and a composition assembles it. Before a new interface, name the standing one whose access it gives: what reads and writes is an IMemory, so ScopedMemory and BlobMemory are memories around a memory. Every type saved is one a reader need not learn. An object that no name fits is a sign that the picture holds its work already.
- A parameter that several types only hand on marks a missing decorator, which takes it and stands around the finished composition: `WarpedMemory` adds the warps once around a memory. Where the order of two decorators decides what a caller may see, the library composes it, and the doc comment names the order.
- An object takes what it works with in its constructor, and a member takes what differs from call to call: `new AuthorScope(authorId)` answers `Includes(post)`. A type parameter that only carries such a value through other types goes with it.
- A member is handed the one thing it uses, ready to use: a warp takes the `ICondition<Post>` of its results. A collection handed over for one of its entries is replaced by that entry.
- The object that holds the data does the work on it: the staged changes of a branch write themselves through `Apply`. An object that is only made from another to act in its place goes.
- The memory of every backend is composed of the same shared parts, `AsMemory`, `AsRecall` and `StoreBranches`, with a `BlueprintMemory` around them; a backend brings its stores and its commit step.
- Every interface has its envelope beside it, and a class that fits an envelope wears it: a class whose one member a lambda states hands that lambda to the envelope, its helpers private and static. `StoredContent` and `TimelineRoutes` show it.
- No internal methods, classes, or members
- Classes that do not implement interfaces are forbidden, except record and record struct types that carry values and have no behaviour
- A record is pure data. Whatever has behaviour is a class, a query among them: it wears AggregateQueryEnvelope or ProjectionQueryEnvelope and keeps the values it asks with private. A query that is warped with them nests a WarpEnvelope, which hands them to the warps that wear it: `tests/Apia.Tests/Query/LatestPostsQuery.cs` shows it. APIA1009 warns where a record has behaviour.
- A record holds values. None of its members is an interface of the code, directly or as an element: an interface stands for an object with behaviour, and a record that holds one carries that behaviour along. The interfaces of the System namespaces pass as values, the read-only collections among them, so `Reads(IReadOnlyDictionary<Guid, Guid> Found, IReadOnlyCollection<Guid> Absent)` holds values. What holds an object is a class that implements an interface. APIA1011 fails the build.
- Marker interfaces are forbidden
- Reflection is forbidden, exception: type inspection
- Public static methods that are not extensions are forbidde
- An extension class is a Smarts, named in the singular for the one thing it composes: IdentitySmarts, WarpSmarts, ScopeSmarts. A smart wraps and does nothing besides: each method's body is one constructor call, or one call to a method that itself wraps. The behaviour belongs to the class a smart constructs.
- A decorator keeps the number of the interface it implements, which for a composition is the plural: IdentitiesWith, WarpsWithAggregate, WarpsWithProjection, ScopesWith each are the whole collection, extended by one more. The singular belongs to the smart, which composes one thing at a time.
- The empty root of a decorator chain is named Empty: EmptyIdentities, EmptyWarps and EmptyScopes hold nothing, and a smart composes the first entry onto them. Empty names a state the collection leaves as soon as something is composed onto it, where a name built on No reads as a settled fact that the memory will have none.
- A namespace is named for its folder, and a folder under a published root carries a name that no type reaches unqualified — a namespace member of an enclosing namespace beats a using alias in C# name lookup, so an alias cannot rescue a shadowed type. See docs/adr/0011-a-namespace-is-named-for-its-folder.md.
- Do not declare a variable when it is not used in more than one place, prefer combined objects and fluent calls, object and method names should always present the intent
- Prefer breaking things up into private static methods, well named, over long hard to read code blocks
- Prefer flat control flows over nested ones
- A lambda parameter that nothing reads is `_`, and a file states the usings it needs.
- A method holds one return statement, and so does an accessor, a local function and a lambda (Elegant Objects). A conditional expression, a switch expression or a Match chooses the value, one line for each case, and a refusal is a case of its own. Where a try, a loop or a catch finds the value, a local carries it to the one return. APIA3001 warns where a second return stands.
- An expression carries one await. What is still on its way is chained and matched through OutcomeSmarts: `await recall.Entity<Post>(id).Match(…)`.
- A union type is spelled once, where it is declared. Where `Match` cannot infer its result from its two cases, a conditional takes its place, which its target types: `await branch.Commit() is { Value: Stale stale } ? stale : tag`.
- A use case that writes states what it requires and then what it does: `answer.Require(known, () => new NoSuchPost(wish.PostId))` for each requirement, then `.Then(…)`, whose body saves or deletes, commits and answers. A requirement is stated in the affirmative, and one that takes a call is named in a variable above the chain. The first requirement that fails answers with its refusal and the body of `Then` stays unrun, so the memory is as it was, and a test holds each refusal to that. `UseCaseEnvelope` hands the body its `IAnswer`. `examples/Timelines/UseCases/Posts/Tagging/PostTagging.cs` shows it.
- A query is asked of a branch or a memory in one call, through QuerySmarts: `branch.Aggregate(new TagsOfPostsQuery(postIds))`, and `Projection` likewise.
- Entities are read of a recall, a branch or a memory in one call, through EntitySmarts, which is the preferred way to read: `recall.Entity<Post>(id)`, `recall.All<Post>()`, `recall.Matching<Post>(post => post.TimelineId == timelineId)`. `Entities<T>()` serves where the entities themselves are handed on or wrapped.
- `UseCases` holds a folder for each entity of the problem domain, named in the plural: `Timelines`, `Posts`, `Tags`. What every use case shares stands in `UseCases` itself. `examples/Timelines/UseCases` shows it.
- An entity's folder holds its record, its identity and its outcomes directly: `Posts/Post.cs`, `Posts/PostIdentity.cs`, `Posts/NoSuchPost.cs`.
- An application declares no interface of its own besides `IUseCase` and the `IAnswer` a use case is handed. A step that several use cases take is a private method in each. A read that a decision rests on goes by id through the recall of the branch, so the commit protects it: `branch.Recall().Entity<Post>(wish.PostId)`.
- `OwnedUseCase` runs a use case in a memory scoped to the person who wishes it, so whatever another person owns reads as missing and the use case answers it as unknown. One `OwnerScope` per entity type names the owner: `new OwnerScope<Post>(post => post.OwnerId, ownerId)`.
- Each use case stands in a folder below, named for what it does there, the entity left to the folder above: `Posts/Tagging/PostTagging.cs`, `Posts/ByOwnerAndTag/PostsByOwnerAndTag.cs`. The queries it alone asks stand beside it.
- A folder's name says what it holds. `SharedQueries` holds the queries that several use cases ask, with their result types.
- The class of a use case holds its request as a nested record named `Wish`: `PostTagging` is asked with `PostTagging.Wish`.
- A use case that changes something is named for what it does, the entity first: `TimelineCreation`, `PostTagging`. A use case that reads is named for what it hands back and by what: `PostsByTimeline`, `TimelinesByOwner`.
- A query ends in `Query`: `PostsByOwnerAndTagQuery`, `PostsAndLabelsQuery`. A class that identifies an entity ends in `Identity`: `PostIdentity`.
- A test starts from a `Scenario` of `Seed`s planted into the memory; what belongs to an entity is handed to its seed as `IBelonging<T>`, and a situation that comes up often is a class wearing `PlantableEnvelope`. `examples/Timelines.Tests/Scenarios` shows it.
- The body of a use case shows its whole flow, one line for each step that matters: what it reads, what it refuses, what it saves and where it commits. A reader follows the use case from the body alone. A well-named method carries the detail of a step and does the one thing its name says.
- A closing parenthesis stands level with the line that opened its pair. Where a pair spans lines, the `)` begins a line of its own at that indentation, behind at most the other closing signs of the same level, and what lies between stands one level deeper. This holds in every file of the repo, tests and examples included. `src/Apia/Identity/GivenIdentity.cs` shows it. APIA2001 fails the build where a `)` stands elsewhere.
- A line holds one step, whatever its length. A call behind the first of its chain begins a line. Where a call holds a call that takes arguments, each of its arguments begins a line. A body of more than one step begins on the line under its `=>`, and the source of a `foreach` on the line under its `in`. A call without arguments, a target-typed `new(…)` and a lambda holding one call count as values. APIA2005 warns.
- A broken fluent chain keeps one step on its first line, a name with its first call or a construction by itself, and gives every further call a line of its own, one level under that line: `recall.Entity<Post>(id)` then `.Match(…)`, `new PostsByTimeline(recall)` then `.Run(wish)`. APIA2002 warns.
- A broken conditional keeps its condition on the first line, and `?` and `:` each begin a line one level deeper; two levels deeper where the condition is a broken chain. `examples/Timelines/UseCases/Posts/ByTimeline/PostsByTimeline.cs` shows one. APIA2003 warns.
- A broken expression-bodied member ends its signature line with `=>`, with `=> await` where the body awaits, and the expression begins the next line. APIA2004 warns.
- Prose in this repo states a fact in the affirmative, and a sentence carries only what holds. The forms "X, not Y", "X rather than Y" and "X statt Y" are out, in doc comments, commit messages and ADR headings as much as in a report: a statement already excludes everything else by saying itself, so naming one of the things it excludes costs the reader a parse and settles nothing. Where the excluded half carries the information, say it as a fact of its own: "A record, where the other outcomes are record structs". A quotation keeps its source's words.
- A doc comment is one sentence where one will do, and describes an object by what it does for its caller.
- No `where T : notnull`. Null does not exist in this API, so the library spends no syntax guarding against it, and a caller who passes one has what it has coming. The constraint stays only at a border where a third-party API demands it.
- Do not use NULL; do not use NULL as a marker. Null is only relevant when required by a third-party API, and then it must be eliminated as quickly as possible and replaced with other patterns.
- Prefer OneOf with different outcomes to null
- Avoid the OneOf.IsTo0...9 methods and prefer the Match method
- Do not cast values to OneOf when not necessary (use implicit conversions)
- A test class is named after the class it tests, with Tests appended: PostgresStoreTests for PostgresStore. A suite that drives an interface across every backend, or holds a surface to its promises, is named for what it holds to instead.
- Test classes have only methods that are tests
- Test classes have no private methods that are no tests
- If records are needed for tests, place them by what the types are: entity types in `Entities`, a query's result type beside the query that produces it. Never in a folder named for the language construct
- One Assert per test

## Agent skills

### Issue tracker

Issues live as GitHub issues in `Meerownymous/Apia`, managed with the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

The five canonical triage roles, used verbatim as label strings. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `CONTEXT.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

### Verifying an issue

Backends behave the same for a use case, and that is carried in every change, never deferred. An issue is
done when every observable difference is closed, a real Postgres ran the whole suite, a measurement
picked the design, and the new tests failed against the old code. See `docs/agents/verifying-an-issue.md`.

### Build and test

Build single-node and without restore: `dotnet build Apia.sln --no-restore /nodeReuse:false /m:1`. `dotnet test` additionally needs local port binding allowed. See `docs/agents/build-and-test.md`.

### Performance review

Ram, File and Postgres, measured by a throwaway `LoadHarness` in `tests/Apia.Tests`. See `docs/agents/performance-review.md`.
