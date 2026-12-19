# Design Rules

`docs/design-rules.md` states the same rules under the same headings, with examples and the rules that have an
analyzer. A change to a rule changes both files. Read it before writing or reviewing code.

Read this file whole, `docs/writing.md` and `GLOSSARY.md` before the first text or the first line of code.

## Objects

- Every object carries data or behaviour; an outcome carries what it is about: `Deleted(Guid Id)`.
- A class implements exactly one interface, and its public members are the ones that interface defines. Constructors, overrides, tests and extension methods stand beside them.
- A class declares four private fields at most; constants and the parameters of its primary constructor come on top. The rest it composes into an object of its own.
- A constructor composes and runs no code: it stores and wraps. A call, a computation or a check happens on first use.
- A record is pure data, and its values are its public members. Whatever has behaviour is a class.
- A type argument is an interface or a record: a class of the code, abstract or not, is named by its interface, `IBlob<Poster>` where `AsBlob<Poster>` stood. The classes of packages and of the SDK pass (APIA1019).
- A record holds values: no member of it is an interface of the code, directly or as an element. The interfaces of the System namespaces pass.
- A class takes what it is made of through its primary constructor, wherever one will do; its further constructors chain to it.
- No getters, no setters.
- Everything is public or private. `internal` and `protected` are forbidden, and so is every way around them. The primary constructor of an abstract class passes.
- Static code is private helpers and extension methods.
- A class has no static field. What several instances share is an object handed to them, and a value that never changes is a `const`.
- A helper that one class alone uses, and whose object stays inside it, is a private type nested in that class.
- Reflection is limited to type inspection.

### Interfaces

- An interface stands alone, has one to five methods, each documented there and without a body, and declares no property.
- A public type carries a doc comment, a test class excepted. So does an interface member and an extension method; a class member that implements an interface member is documented there.
- The library keeps few interfaces, because a reader learns it through them. Two shapes with the same member stay one interface, and the classes carry the difference in their names: ProcessGuard and DirectoryGuard are both IGuard. Classes may be many.
- `src/Apia` holds only interfaces that every backend shares. What one backend needs stays in its project.

### Null

- No null. It stays at the border of a third-party API and is replaced there at once. The border is marked by `#pragma warning disable APIA1016` around the one statement that touches it, and a comment above names the API.
- An outcome is a `OneOf`: answer it with `Match` (never `IsT0`, `AsT0`), and let a value become one by implicit conversion.
- Whoever leaves the refusal to an exception takes `branch.CommitOrThrow()` or `entities.EntityOrThrow(id)`.
- `memory.Commit(async branch => …)` and `memory.CommitOrThrow(…)` run a block on a new branch and commit it. APIA7002 warns of a commit whose outcome nothing reads.
- No `where T : notnull`, unless a third-party API demands it.

## Names

- A name answers what the signature leaves open. Cover the name and read the rest: `IMemory ___(IMemory)` leaves open what becomes of the memory, so it is Imprinted. A signature that leaves nothing open takes the plain word of the domain: `IRecall Recall()`, `IBlueprint[] blueprints`. This holds for every name a change brings: classes, methods, parameters, locals, tests.
- An object's name says what it IS. Handler, Producer and Factory are avoided.
- An interface is named for how it behaves, whoever uses it: IGuard.
- A class is named for what is special about it, and the name says what that is: ChangeStagingStores stage changes, where SpecialisedStores says only that something is different. Special, Custom, Plain and Default leave the same question open.
- A class carries the noun of its interface in the number the interface has, and a word of its own: never `Blueprint` for an IBlueprints.
- A name holds four words at most. The folder and the signature carry the rest: `PostgresFeedWarp` in `Backend`, where `PostgresFeedByMemberWarp` stood. A test method and the Tests of a test class stay out of the count.
- The pillars of the library are pictures and carry its story: Memory, Recall, Blueprint, Branch, Warp. Each lends its picture to the names around it: a memory memorizes, a blueprint imprints, a warp bypasses. Every other word is meant literally.
- A method and a function have their own shapes (Methods and functions).
- A private static method is named like an object, for what it represents: WithoutRevisions. Its doc comment describes that, the mechanism left to the code.
- An adjective needs its noun, for a name read alone answers "what?": `Plain()` → `StoreMemory()`. A participle takes its noun from the argument: `Imprinted(memory)`. This holds for parameters and locals too: `rested` → `revisionReads`. The standing adjectives (Words) stand alone, and so does a bool, for it states a fact: `known`.
- The analyzers APIA4001 and APIA4002 hold the build to the noun of the interface and capitals to constants alone. APIA4009 warns of a name of more than four words. The rest is held by the questions below, ahead of the first build: a name that fails one is never shown.
- A constant is written in capitals and named for the quantity or the thing it is, its unit included: MAX_LOG_BYTES, TURN_FILE_NAME. A constant is a `const`, and it alone is written in capitals. A number that stands for something is a constant, and one built from others spells the sum: LONG_DIGITS + 1.
- A name leaves the word Type out, and so does every sentence about the domain: a doc comment, the glossary, a report. They speak of the entity, where the signature already says `<T>`: "The store of one entity" stands for "The store of entities of type T". What an `IBlueprint[]` hands over are `blueprints`. The analyzers APIA4003 and APIA4004 hold doc comments and names to it.
- What an object belongs to is shown by the folder it stands in, and by where that folder stands. Its name and its doc comment leave it out.
- Namespaces follow the folders, and a folder's name is one that no type already has (docs/adr/0011).

### Finding a name

1. Write the doc comment first, one sentence that describes the object by itself (Prose). The name is this sentence, shortened.
2. Read the names of every other implementer: `git grep -nE ": (IStore|StoreEnvelope)(<|\(|$)"`.
3. End the name with the noun of the interface, in its number: IStore → Store, IStores → Stores. The noun belongs to the implementers.
4. Put in front what the others lack, in one of the shapes and with the words in use. It is a thing or a deed: Store, ChangeStaging.
5. Ask every adjective back: in what, how, by whom? The name holds the answer.
6. Hold the name against the questions.

"The given contents, noting the location of each write and each removal" → IContents, noting → LocationNotingContents.

### Shapes

- keeps its data in a medium → medium, noun: RamMemory, FileStore
- is made of another object → its noun, noun: StoreCommit
- does something of its own in a call it passes on → what it acts on, verb in -ing, noun: ConditionVerifyingStores, TurnTakingStore, RetryingCommit
- sorts what passes by something the call hands it → verb in -ing, By, that thing, noun: FilteringByConditionStores
- gives back what another one holds, selected or changed → participle, noun: ScopedRecall, WarpedMemory, ImprintedMemory
- is several as one → Joined, noun: JoinedIdentities
- is everything of a kind → All ahead of every other word: AllBlobEntities
- is a collection extended by one → noun in its number, With: IdentitiesWith
- is about one entity → Entity, noun: EntityBlueprint, EntityIdentities
- is a collection of nothing → Empty, noun: EmptyWarps
- turns what it is given into an X and adds nothing → AsX: AsIdentity
- answers with what it is given → Given, noun: GivenContent
- is a condition → the fact it states about an entity: AlwaysTrue, IsInScope
- is a fact → what holds: IsStorable
- is an outcome → what came of it: Committed, NoSuchPost
- is an extension class → the one thing it composes, singular, Smarts: IdentitySmarts

A noun in front leaves open how it belongs to the noun behind it, and a reader fills the gap with the names they know: a FileStore keeps its data in files, so a BlueprintMemory would keep blueprints. It keeps entities, and the blueprints only shaped it. A participle fills the gap: ImprintedMemory says what happened to the memory, and the verb names the doer, for blueprints alone imprint. So a noun stands in front where the object keeps its data in it or is made of it, and a participle where something was done to it.

### Methods and functions

- hands out something of its own → noun: `memory.Recall()`
- gives back what it is handed, changed → participle: `blueprint.Imprinted(memory)`, `Included(results)`
- gives back its collection, one thing more or less → With, Without: `identities.With(member)`, `WithoutRevisions(changes)`
- makes something else of what it is handed → what it makes: `Summaries(author)`; where only the form changes, AsX: `AsJson(results)`
- acts → verb, and it stays one where it answers what came of it: `branch.Commit()`, `guard.Run(work)`
- answers a bool → the fact: `scope.CanRead(post)`
- a function handed over that makes one thing of another → XasY: `Func<IIdentities, IMemory> identitiesAsMemory`
- a function that takes nothing or several things → what it gives: `now`, `answer`; that answers a bool → the fact: `bypasses`

Finding one:

1. Write the call as its caller has it, a gap for the name: `blueprint.___(memory)`.
2. Say what the owner does to the argument, with the verb its own name brings along: a blueprint imprints, a scope narrows, a warp bypasses. The shape turns the verb into the name.
3. Write three candidates, and hold each against the questions. Memory leaves open what the signature leaves open, Extended would be true of any decorator, Imprinted stays.
4. Read the call aloud: `blueprint.Imprinted(memory)`.
5. Where every candidate fails, the signature is at fault: a parameter too many, or two jobs in one. Change it, and the name is there: `IIdentities Extended<T>(IIdentities)` → `IIdentities Identities<T>()`.

The analyzers APIA4005 and APIA4006 hold the build to XasY and to the participle.

### Words

A word has one meaning throughout, and a meaning has one word. `GLOSSARY.md` holds the words of the domain and those to avoid. given: handed over in the constructor or the call. inner: the parameter a decorator decorates. staged: waiting to be written. stored: written, and there for everyone. saved, removed: handed over to be written, to be deleted. These six are the standing adjectives. Noting: writing down what passes, into what it is given. Staging: laying changes ready to be written. Verifying: letting pass what holds, throwing at the rest. Filtering: letting pass what holds, dropping the rest. Resolving: putting the value in place of what stands for it. TurnTaking: running while it holds a turn of a guard. Remembering: answering again with what it answered before. Forbidding: answering that it is not allowed. Belonging: planted along with the entity it belongs to.

### Questions to a name

Each question has turned a name down before.

- Is it true wherever the object is used? BranchContents → LocationNotingContents
- Would it be false for every other implementer? CommitStep → StoreCommit
- Does it say what sets the object apart? SpecialisedStores → ChangeStagingStores, PlainMemory → StoreMemory
- Is a noun in front what the object is made of, or keeps its data in? BlueprintMemory, which keeps no blueprints → ImprintedMemory
- Is every word meant literally, the pillars aside? Vault → Entities, PatientCommitStep → RetryingCommit
- Is the adjective true of its noun? TranslatableEntities → ConditionVerifyingStores
- Does it say which kind of object it is? GivenPostCount → GivenPostCountWarp, LabelsOfPost → BelongingTags
- Does its noun belong to an interface it implements? AuthorScopes → AuthorScopeBundle
- Does it name all the object gives? AllStagedEntities → AllStoredStagedEntities
- Does it tell the object from what it holds? EveryEntity → AlwaysTrue
- Does it say what the object is, its making and mechanism left to the code? HandWrittenPostCount → GivenPostCountWarp
- Does every word add something? FileEntityStore → FileStore
- Does it hold four words at most? PostgresFollowerCountByMemberWarp → PostgresFollowerCountWarp
- Does it answer "what?", read alone? plain → identitiesAsMemory
- Does it answer what the signature leaves open? Memory(IMemory) → Imprinted(IMemory)
- Does it hold for every case it could be handed? A single case becomes a parameter: NamedAda → GreetingUser, which is given the user

## Patterns of the library

### Decorate and compose

- Small objects, composed. Something new joins what the library already has: a decorator of a standing interface extends it, and a composition assembles it.
- Before a new interface, name the standing one whose access it gives: what reads and writes is an IMemory.
- Every type saved is one a reader need not learn. An object that no name fits is a sign that another one holds its work already.
- A smart wraps: its body is one constructor call, or one call to a method that wraps. OutcomeSmarts alone awaits what it extends and passes one call on. A smart that would answer by logic of its own is an object: `new IsStorable(text).Holds()`, `new EntityScope<Post>(scopes).CanWrite(post)`.
- What a memory does for one entity beyond storing it is a feature of that entity's blueprint (`IFeature`): `BlobFeature`, `SeldomWrittenFeature`. A new option of a memory looks there before it adds a constructor parameter.
- A feature has a smart that hands it to the blueprint of its entity: `.SeldomWritten()`, `.WithBlobs(contents)`. The array of features in the constructor stays beside it.
- A blueprint and a feature set a memory up: they decorate its stores and its memory, and answer nothing at run time. What runs is the work of the store they decorate: the store of a seldom written entity counts its own commits.
- A decorator, a scope or a test fixture that a second project would write again stands once, in the library or in `tests/Apia.Test.Shared`: `CommitDelayingMemorizing`, `OwnerScopes`, `ChangeForbiddingScopes`, `Apia.Test.Shared.Backends`. A project keeps what speaks its own domain.

### Envelope

- Every interface has its envelope beside it, and a class wears the envelope by default, in `src`, `tests` and `examples` alike.
- The wearer hands a composed object or a lambda to the constructor, forwards nothing itself, and keeps its helpers private and static.
- An envelope takes a lambda for each member, or its interface. A decorator hands on the members it leaves alone: `inner.Entity`.
- A lambda states no generic member. So a class whose interface has one, such as `IRecall` or `IStores`, implements it by itself (docs/adr/0058). APIA1020 holds the build to this.
- An envelope that every read would make anew is made once and kept: `src/Apia/Memory/AsRecall.cs`.
- The scopes of an entity state their rule once, as an expression, where it holds for reading, saving and removing:
  `ScopesEnvelope(new EntityScopes<Post>(post => post.AuthorId == authorId))`.
- A bundle lists its scopes flat, and the first that covers an entity decides:
  `ScopesEnvelope(new AuthorScopes(userId), new CommenterScopes(userId))`.
- `IGuard` has a class that takes the lambda, so every other guard wears the envelope: `GuardEnvelope(new LambdaGuard(async work => …))`. On a path every read takes, the lambda leaves the work unwrapped: `LambdaPairGuard`.

### A shared parameter becomes a decorator

- A parameter that several types only hand on marks a missing decorator, which takes it and stands around the finished composition: WarpedMemory.
- Where the order of two decorators decides what a caller may see, the library composes it, and the doc comment names the order.
- A memory is scoped by itself, `memory.Scoped(scopes)`, and takes its warps along. `ScopedMemory` is for a memory that is handed warps of its own (docs/adr/0051).

### The constructor takes what stays

- An object takes what it works with in its constructor, and a member takes what differs from call to call: `new AuthorScope(authorId)` answers `CanRead(post)`. A type parameter that only carries such a value through other types goes with it.

### A member takes only what it uses

- A member is handed the one thing it uses, ready to use. A collection handed over for one of its entries is replaced by that entry.

### Data does its own work

- The object that holds the data does the work on it. An object that is only made from another to act in its place goes.

### One composition for every backend

- The memory of every backend is composed of `AsMemory`, `AsRecall` and `StoreMemorizing`, with an `ImprintedMemory` around them; a backend brings its stores and its commit.

### Query

- A query is a class that wears AggregateQueryEnvelope or ProjectionQueryEnvelope, and its name ends in `Query`.
- A warp's name ends in `Warp`: GivenPostCountWarp.
- A query keeps the values it asks with private. A query that a warp answers hands them as a record named `Terms`, nested in the query, to the TermedAggregateQuery or TermedProjectionQuery it is made of: `tests/Apia.Tests/Query/LatestPostsQuery.cs`. A query without a warp needs no terms and stays a lambda.
- A query that a warp answers and that asks with no values hands an empty `Terms`. A warp wears AggregateWarpEnvelope or ProjectionWarpEnvelope, made for the `Terms` of its query. It names those `Terms`; only an abstract warp leaves them open as a type parameter. It narrows every entity it reads past its recall by the scopes it is handed: `new IsInScope<Post>(scopes)`. APIA6001 to APIA6003 hold the build to this.

## Patterns of an application

### Use case

`examples/Timelines/UseCases/Posts/Tagging/PostTagging.cs` shows one.

- The body shows the whole flow, one line for each step that matters: what it reads, what it refuses, what it saves and where it commits. A well-named method carries the detail of a step.
- The request is a nested record named `Wish`.
- A use case that writes states what it requires, `answer.Require(known, () => new NoSuchPost(wish.PostId))` for each requirement, and then what it does, `.Then(…)`, whose body saves or deletes, commits and answers. `UseCaseEnvelope` hands it the `IAnswer`.
- A requirement is stated in the affirmative, and one that awaits is named in a variable above the chain: `known`.
- The first requirement that fails answers with its refusal and `Then` stays unrun. A test holds each refusal to that.
- A use case that writes reads through its branch alone. A read that a decision rests on goes by id through the recall of the branch: `branch.Recall().Entities<Post>().Entity(wish.PostId)`. A read of another context's entity goes the same way, for an application keeps one memory and a bounded context is a scope over it (README, Modelling).
- What many may change at once is an entity for each event or each unit. A query counts them. A like is a `Like`, where `post with { Likes = post.Likes + 1 }` stood. APIA7001 warns of the latter (docs/adr/0062).
- A bounded context is a memory scoped, `memory.Scoped(new DiscussionScopes())`, whose scopes let its use cases save and remove their own entities and read every other one: `examples/SocialNetwork/UseCases/ContextScopes.cs`. An entity kept in another system gets a store of its own in the one memory.
- `OwnedUseCase` runs a use case in a memory scoped to the person who wishes it. One `OwnerScopes` per entity names the owner.
- An application declares two interfaces of its own, `IUseCase` and `IAnswer`. A step that several use cases take is a private method in each.
- A use case whose commit goes stale runs once more, decided afresh on a fresh branch with fresh scopes, and answers as that run does; a second stale commit answers the refusal. A decorator around the whole run does it: `memory.ScopedUseCase(…).RetryingOnStale()`.

### Reading

- A read goes through the entities: `recall.Entities<Post>().Entity(id)`, `.All()`, `.Matching(…)`. EntitySmarts gives the entities of a branch and of a memory the same way: `branch.Entities<Post>()` is a `BranchEntities<Post>`.
- An aggregate query is asked of a branch or a memory: `branch.Aggregate(new TagsByPostsQuery(postIds))` is a `BranchAggregate`. A projection is asked of a recall: `branch.Recall().Projection(…)`.

### Folders

- `UseCases` holds a folder for each entity, named in the plural. What every use case shares stands in `UseCases` itself.
- An entity's folder holds its record, its identity, whose name ends in `Identity`, and its outcomes.
- Each use case stands in a folder below, named for what it does there, the entity left to the folder above: `Posts/Tagging/PostTagging.cs`.
- A use case that changes something is named for what it does, the entity first: TimelineCreation. One that reads is named for what it hands back and by what: PostsByTimeline.
- A query that one use case asks stands beside it. `SharedQueries` holds the ones several use cases ask, with their result types.

## Tests

- A test class is named after the class it tests, with Tests appended. A suite that drives an interface across every backend, or holds a surface to its promises, is named for what it holds to.
- A test class holds tests only, and a test asserts once. A private static helper, a private type nested in the class and a private constant stand beside the tests. A helper that asserts counts as an assertion, and so does `Assert.Multiple`. An assertion whose value another assertion compares leads up to it: `Assert.Equal(message, Assert.Throws<…>(…).Message)` asserts once.
- A new test fails against the old code, and the whole suite runs against a real Postgres.
- A type made for tests stands by what it is: an entity in `Entities`, a query's result beside the query.

### Scenario

- A test starts from entities planted into the memory, and runs only the use case it tests.
- What belongs to an entity is handed to its `Seed` as `IBelonging<T>`, whose name begins with Belonging: BelongingTags. A `Scenario` plants several seeds as one, and a situation that comes up often is a class wearing `PlantableEnvelope`: `examples/Timelines.Tests/Scenarios`.

## Code shape

### Flow

- A method, an accessor, a local function and a lambda hold one return statement. A conditional, a switch expression or a Match chooses the value, one line for each case; where a try, a loop or a catch finds it, a local carries it to the return. An iterator yields where its elements come from, in as many places as it streams from: joining two streams in one `yield return` made a stream for each element and cost a tenth more (docs/adr/0041).
- An expression carries one await. OutcomeSmarts chains what is still on its way: `await recall.Entities<Post>().Entity(id).Match(…)`.
- A union is spelled once, where it is declared. Where Match cannot infer its result, a conditional takes its place: `await branch.Commit() is { Value: Stale stale } ? stale : tag`.
- Long blocks break into well-named private static methods, and control flow stays flat.
- A local is declared where it is read twice, or where its value cannot stand where it is read. A local declared only to say once what its value is goes, and its value stands where it is read: APIA3002 warns of it.
- A lambda parameter that nothing reads is `_`, and a file states the usings it needs.
- An arm of a `Match` that answers `true` is named for its case, for it is the fact asked about:
  `.Match(_ => false, stale => true)`.

### Layout

In every file, tests and examples included; the analyzers APIA2001 to APIA2006 check it.

- A line holds one step, whatever its length. A call behind the first of its chain begins a line, unless it follows a closing line. Where a call holds a call that takes arguments, each of its arguments begins a line. A body of more than one step begins on the line under its `=>`, and the source of a `foreach` under its `in`. A call without arguments, a target-typed `new(…)` and a lambda holding one call count as values.
- A closing parenthesis stands level with the line that opened its pair. Where a pair spans lines, the `)` begins a line of its own, behind at most the other closing signs of the same level, and what lies between stands one level deeper: `src/Apia/Identity/IdVerifyingIdentity.cs`.
- A call follows the closing line before it: where a line begins with closing signs and holds nothing else, the next `.` stands behind them, `).Plant(memory);`.
- A broken chain keeps one step on its first line, a name with its first call or a construction by itself. Every further call has a line of its own, one level under that line, or follows the closing line there.
- A broken conditional keeps its condition on the first line, and `?` and `:` each begin a line one level deeper; two levels where the condition is a broken chain.
- A broken expression body ends its signature line with `=>`, or with `=> await` where the body awaits, and the expression begins the next line.

## Prose

`docs/writing.md` holds the rules, the form and the limit of every text: doc comment, commit message, issue, pull request, ADR, README and an entry in a standing document. Read it before writing one. `scripts/prose-check` and APIA4008 hold the build to it.

- A sentence carries one statement and twenty-five words at most, in the affirmative. The forms "X, not Y", "X rather than Y" and "X statt Y" are out. A quotation keeps its source's words.
- The simple word wins, and an example takes the place of an explanation.
- A doc comment is one sentence. It says what the object is, in the words of its name, and adds one behaviour at most: the one a caller would expect otherwise. It leaves the parameters out, for the signature shows them.
- A doc comment describes its object from outside. What runs inside it, who uses it and what comes before or after stay out. The reason a step needs stands in the body, as a `//` at that step. `/naming-review` reads every doc comment for this.
- The title of an issue is an order and begins with its verb: "Add a dotnet template that sets up a use case".
- The title of a pull request is an order too. It names what the change does and what that reaches: "Share a turn among all processes on a database, so they stay within its connections".
- "We" are the reader and the writer, as in pair programming: we build the app of Ada and Bob with Apia. "We swap the storage in one line." A doc comment describes its object.
- What the technology does, it does itself, above all where it takes time: "A count of them all takes 6.4 s."
- A new word comes behind the wish it answers: "If we want to ask for a bunch of entities, we create an aggregate."
- A reason says what we want or do not want, and names the case: "We do not want a change to get lost if two people save at once." This holds for every `## Why` and for the README.
- An issue states its situation, then `## Why`, `## Wish` and `## Done when`. A pull request states `## What`, `## Why` and `## Verified`. An ADR states `## Decision`, `## Why`, `## Consequences` and `## Rejected`.
- An issue that a skill publishes takes this form too, whatever template the skill brings. The sections of its template feed the four parts.
- A special case stands in its ADR, and every other text links there. Advice on how to use the library stands in `README.md`.

## Working on a change

- A pattern or a bad spot that is pointed out is applied to every place, and written down here and in `docs/design-rules.md`.
- A crash found on the way is fixed in the same change.
- This file, `docs/writing.md` and `GLOSSARY.md` are read whole before the first text or the first line of code.
- A problem found on the way is solved in the change at hand. A new issue is filed when the user asks for one.
- A report asks as a decision only what the user has to choose, with the choices. What is settled, chosen already or a limit stands as a note.
- A decision asked of the user opens with why we do the work, whether we reach that goal, and where we fall short. The choices follow.
- A grilling asks one question a round, with a recommendation, and waits for the answer.
- A question that rests on an ADR or another doc quotes the passage it rests on.
- An answer to the user gives the essential in a few short sentences of everyday words, and more on request. It follows `docs/writing.md`, in German as in English.
- A new shape of code is shown as a short snippet, and building starts after the user's yes. An agreed design is built as agreed, and a reason to change it goes to the user first.
- A brief to a subagent names the goal, the limits and the rules, and leaves the solution open. Work that changes an interface comes back as a sketch first.
- A word limit in a brief leaves out the list or table it asks for. So a report keeps every entry, in the briefs of skills too.
- A rule, a correction or a preference of the user is written into the repo, in the file it belongs to. The memory of an agent stays empty.
- The External Memory Pattern as the user tells it is the target, and the code lags behind it. Where the two differ, a report names a gap in the code.
- Apia is in alpha and runs in no production database, so a change takes the better stored format without a migration.
- A finished change is checked out, detached, in the main checkout, where the user reads it in Rider, and is pushed after they have looked. Where the main checkout holds uncommitted changes, the agent asks first.
- Reading the state of the machine beyond the project, such as the battery, power settings or processes, waits for the user's yes. The project, its builds, its tests and its Postgres stay free.

## Agent skills

### Issue tracker

Issues live as GitHub issues in `Meerownymous/Apia`, managed with the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

The five canonical triage roles, used verbatim as label strings. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

### Verifying an issue

Backends behave the same for a use case, and that is carried in every change, never deferred. An issue is
done when every observable difference is closed, a real Postgres ran the whole suite, a measurement
picked the design, and the new tests failed against the old code. See `docs/agents/verifying-an-issue.md`.

### Build and test

Build single-node and without restore: `dotnet build Apia.sln --no-restore /nodeReuse:false /m:1`. `dotnet test` runs from the Terminal panel, outside the sandbox. See `docs/agents/build-and-test.md`.

### Performance review

Every structural change is measured on Ram, File and Postgres, by a throwaway `LoadHarness` in `tests/Apia.Tests`. See `docs/agents/performance-review.md`.

### Change-cost experiment

The token cost of a change, Apia against EF Core, is measured in a repository of its own. See `docs/agents/change-cost-experiment.md`.
