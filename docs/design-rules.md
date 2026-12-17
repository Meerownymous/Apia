# Design rules

The rules the code of this repo is held to, with an example where one helps. `claude.md` states the same rules under
the same headings for agents, so a change to a rule changes both files. [Analyzers](#analyzers) lists the rules the
build checks; a review holds the rest.

## Objects

- Every object carries data or behaviour. An outcome carries what it is about: `Deleted(Id)`, `NotFound(Id)`,
  `None(Sought)`, `Committed(Changes)`.
- A class implements exactly one interface, and its public members are the ones that interface defines. Constructors,
  overrides, tests and extension methods stand beside them.
- A class declares four private fields at most; its constants and the parameters of its primary constructor come on
  top. What it holds beyond that, it composes into an object of its own.
- A constructor composes and runs no code: it stores what it is given and wraps it in new objects. A call, a
  computation or a check happens on first use, as `ReadIds` defers its set.
- A record is pure data, and its values are its public members. Whatever has behaviour is a class.
- A type argument is an interface or a record. A class of the code, abstract or not, is named by the interface it
  implements: `IEntities<IBlob<Poster>>`, where `AsBlob<Poster>` stood. The classes of packages and of the SDK pass.
- A record holds values. An interface of the code stands for an object with behaviour, so a record holds none, directly
  or as an element. The interfaces of the System namespaces pass as values: `Reads` holds an
  `IReadOnlyDictionary<Guid, Guid>`.
- A class takes what it is made of through its primary constructor, wherever one will do, and its further constructors
  chain to it.
- Objects have behaviour in place of getters and setters.
- Everything is public or private. The primary constructor of an abstract class is protected by the language, and passes.
- Static code is private helpers and extension methods.
- A class has no static field. What several instances share is an object handed to them, and a value that never changes
  is a `const`: `IdVerifyingIdentity` kept its compiled ids in a static table, and `EntityIdentities` now holds the one
  it compiles.
- A helper that one class alone uses, and whose object stays inside it, is a private type nested in that class:
  `PostTagging` holds its `TagPairIdentity`.
- Reflection is limited to type inspection.

### Interfaces

- An interface stands alone, has one to five methods, each documented there and without a body, and declares no
  property.
- A public type carries a doc comment, a test class excepted: its name says what it holds to. So does an interface
  member and an extension method. A class member that implements an interface member is documented there.
- The library keeps few interfaces, because a reader learns it through them. Two shapes with the same member stay one
  interface, and the classes carry the difference in their names: `ProcessGuard` and `DirectoryGuard` are both `IGuard`.
- `src/Apia` holds only interfaces that every backend shares. What one backend needs stays in its project.

### Null

- Null stays at the border of a third-party API, and is replaced there at once. The border is marked by
  `#pragma warning disable APIA1016` around the one statement that touches it, and a comment above names the API:
  `ShownValuesIdentity.IsAbsent`.
- Elsewhere an outcome is a `OneOf`. `Match` answers it, and a value becomes one by implicit conversion.
- Whoever leaves the refusal to an exception takes `branch.CommitOrThrow()` or `entities.EntityOrThrow(id)`.
- `memory.Commit(async branch => …)` and `memory.CommitOrThrow(…)` run a block on a new branch and commit it. APIA7002 warns of a commit whose outcome nothing reads.
- Generic parameters go without `where T : notnull`, unless a third-party API demands it.

## Names

- A name answers what the signature leaves open. Cover the name and read the rest. A signature that leaves nothing
  open takes the plain word of the domain: `IRecall Recall()`, `IBlueprint[] blueprints`. This holds for every name a
  change brings: classes, methods, parameters, locals, tests.

  | The signature | What it leaves open | The name |
  | --- | --- | --- |
  | `IMemory ___(IMemory)` | what becomes of the memory | `Imprinted`, where `Memory` stood |
  | `Func<IIdentities, IMemory> ___` | what it makes of what | `identitiesAsMemory`, where `plain` stood |
  | `bool ___(T entity)` | which fact it states | `CanRead` |

- An object's name says what it is. `Handler`, `Producer` and `Factory` are avoided.
- An interface is named for how it behaves, whoever uses it: `IGuard` gives each piece of work its turn.
- A class is named for what is special about it, and the name says what that is. `SpecialisedStores` says only that
  something is different, and a reader asks "specialised in what?"; `ChangeStagingStores` answers: they stage changes.
  `Special`, `Custom`, `Plain` and `Default` leave the same question open.
- A class carries the noun of its interface in the number the interface has, and a word of its own. `Blueprint<T>`, an
  `IBlueprints`, broke both halves: the bare name says nothing special, and the one class had the plural's interface.
  It became `EntityBlueprint<T>`, an `IBlueprint`.
- A name holds four words at most, for a reader takes in four at a glance. The folder and the signature carry the
  rest. A test method and the `Tests` of a test class stay out of the count.

  | Turned down | Became | What carries the rest |
  | --- | --- | --- |
  | `PostgresFeedByMemberWarp` | `PostgresFeedWarp` | the `Terms` of its query name the member |
  | `PeakLoadsWarpedFreshMemoriesBundle` | `WarpedMemoriesBundle` | its folder holds one warp alone |
  | `SchemaAndLikeCountTableCreation` | `LikeCountSetup` | a setup makes the schema and the table |
- The pillars of the library are pictures and carry its story: `Memory`, `Recall`, `Blueprint`, `Branch`, `Warp`. Each
  lends its picture to the names around it: a memory memorizes, a blueprint imprints, a warp bypasses. Every other word is meant literally.
- A method and a function have their own shapes ([Methods and functions](#methods-and-functions)).
- A private static method is named like an object, for what it represents: `WithoutRevisions`. Its doc comment describes
  that, the mechanism left to the code.
- A constant is written in capitals and named for the quantity or the thing it is, its unit included: `MAX_LOG_BYTES`,
  `TURN_FILE_NAME`. A constant is a `const`, and it alone is written in capitals. A number that stands for something
  is a constant, and one built from others spells the sum: `HEAD_BYTES = LONG_DIGITS + 1`.
- A name leaves the word `Type` out, and so does every sentence about the domain: a doc comment, the glossary, a
  report. They speak of the entity. The signature already says `<T>`, and a comment that spells it out describes the
  compiler's view:

  | Spells out the signature | Speaks of the entity |
  | --- | --- |
  | A blueprint of one entity type. | A blueprint of one entity. |
  | The store holding entities of type T. | The store of one entity. |
  | Scopes, one for each entity type they cover. | Scopes, one for each entity they cover. |

  Names follow the same rule: what an `IBlueprint[]` hands over are `blueprints`, and a commit changed an `Entity`.
- An adjective needs its noun, for a name read alone answers "what?": the method `Plain()` became `StoreMemory()`. A
  participle takes its noun from the argument: `Imprinted(memory)`. This holds for parameters and locals too: `rested`
  became `revisionReads`. The standing adjectives ([Words](#words)) stand alone, and so does a `bool`, for it states a
  fact: `known`.
- What an object belongs to is shown by the folder it stands in, and by where that folder stands. Its name and its doc
  comment leave it out.
- Namespaces follow the folders, and a folder's name is one that no type already has
  ([ADR-0011](adr/0011-a-namespace-is-named-for-its-folder.md)).

### Finding a name

1. Write the doc comment first, one sentence that describes the object by itself ([Prose](#prose)). The name is this
   sentence, shortened.
2. Read the names of every other implementer of the interface: `git grep -nE ": (IStore|StoreEnvelope)(<|\(|$)"`.
3. End the name with the noun of the interface, in its number: an `IStore` ends in `Store`, an `IStores` in `Stores`.
   This noun belongs to the implementers, so a reader who meets it knows the members.
4. Put in front what the others lack, in one of the [shapes](#shapes) and with the [words](#words) in use. It is a
   thing or a deed: `Store`, `ChangeStaging`.
5. Ask every adjective back: in what, how, by whom? The name holds the answer.
6. Hold the name against the [questions](#questions-to-a-name).

The sentence "The given contents, noting the location of each write and each removal" is an `IContents`, and its
noting sets it apart: `LocationNotingContents`.

### Shapes

| The object | Its name | Examples |
| --- | --- | --- |
| keeps its data in a medium | medium, noun | `RamMemory`, `FileStore`, `PostgresContents` |
| is made of another object | noun of that object, noun | `StoreCommit`, `StoreBranch`, `StoreMemory()` |
| does something of its own in a call it passes on | what it acts on, verb in -ing, noun | `ConditionVerifyingEntities`, `TurnTakingStore`, `RetryingCommit` |
| sorts what passes by something the call hands it | verb in -ing, `By`, that thing, noun | `SiftingByConditionStores` |
| gives back what another one holds, selected or changed | participle, noun | `ScopedRecall`, `WarpedMemory`, `ImprintedMemory`, `StoredEntities` |
| is several as one | `Joined`, noun | `JoinedIdentities`, `JoinedBlueprint` |
| is everything of a kind | `All` ahead of every other word | `AllStoredEntities`, `AllBlobEntities` |
| is a collection extended by one | noun in its number, `With` | `IdentitiesWith`, `WarpsWithProjection` |
| is about one entity | `Entity`, noun | `EntityBlueprint`, `EntityIdentities` |
| is a collection of nothing | `Empty`, noun | `EmptyIdentities`, `EmptyWarps` |
| turns what it is given into an `X` and adds nothing | `AsX` | `AsIdentity`, `AsMemory` |
| answers with what it is given | `Given`, noun | `GivenContent`, `GivenPostCountWarp` |
| is a condition | the fact it states about an entity | `AlwaysTrue`, `IsInScope` |
| is a fact | what holds | `IsStorable` |
| is an outcome | what came of it | `Committed`, `Stale`, `NoSuchPost` |
| is an extension class | the one thing it composes, singular, `Smarts` | `IdentitySmarts`, `OutcomeSmarts` |

#### A noun or a participle in front

A noun in front leaves open how it belongs to the noun behind it, so a reader fills the gap with the names they know. A
`FileStore` keeps its data in files, and by that pattern a `BlueprintMemory` keeps blueprints. It keeps entities, and
the blueprints only shaped it: the name sends the reader the wrong way.

A participle fills the gap, for its verb says what happened. An `ImprintedMemory` is a memory, and something imprinted
it. Who did follows from the verb, which belongs to one pillar alone: blueprints imprint, warps warp, scopes scope. So
the participle names the doer along with the deed, and the name stands beside `WarpedMemory` and `ScopedMemory`.

- A noun stands in front where the object keeps its data in it, or is made of it: `FileStore`, `StoreCommit`.
- A participle stands in front where something was done to the object. Its verb is the one the doer brings along.

Queries, use cases, identities and test classes have their shapes under [Query](#query), [Folders](#folders) and
[Tests](#tests).

### Methods and functions

| The method or the function | Its name | Examples |
| --- | --- | --- |
| hands out something of its own | noun | `memory.Recall()`, `blueprint.Identities()` |
| gives back what it is handed, changed | participle, the argument its noun | `blueprint.Imprinted(memory)`, `Included(results)` |
| gives back its collection, one thing more or less | `With`, `Without` | `identities.With(member)`, `WithoutRevisions(changes)` |
| makes something else of what it is handed | what it makes, and `AsX` where only the form changes | `Summaries(author)`, `AsJson(results)` |
| acts | verb, and it stays one where it answers what came of it | `branch.Save(post)`, `branch.Commit()`, `guard.Run(work)` |
| answers a `bool` | the fact it states | `scope.CanRead(post)`, `CanWrite(post)` |
| is handed over, and makes one thing of another | `XasY` | `identitiesAsMemory`, `wishAsOwnerId` |
| is handed over, and takes nothing or several things | what it gives | `now`, `answer` |
| is handed over, and answers a `bool` | the fact it states | `bypasses` |

Finding one:

1. Write the call as its caller has it, a gap for the name: `blueprint.___(memory)`.
2. Say what the owner does to the argument, with the verb its own name brings along: a blueprint imprints, a scope
   narrows, a warp bypasses. The shape turns the verb into the name.
3. Write three candidates, and hold each against the [questions](#questions-to-a-name). `Memory` leaves open
   what the signature leaves open, `Extended` would be true of any decorator, `Imprinted` stays.
4. Read the call aloud: `blueprint.Imprinted(memory)`.
5. Where every candidate fails, the signature is at fault: a parameter too many, or two jobs in one. Change it, and
   the name is there. `IIdentities Extended<T>(IIdentities)` took the identities it added to and found no name of its
   own; `IIdentities Identities<T>()` gives those of the feature alone.

### Words

A word has one meaning throughout, and a meaning has one word. The [glossary](../CONTEXT.md) holds the words of the
domain and those to avoid; these are the words for what objects do. The first six are the standing adjectives:

| Word | Meaning |
| --- | --- |
| `given` | handed over in the constructor or the call |
| `inner` | the parameter that a decorator decorates |
| `staged` | waiting to be written |
| `stored` | written, and there for everyone |
| `saved`, `removed` | handed over to be written, to be deleted |
| `Noting` | writing down what passes, into what it is given |
| `Staging` | laying changes ready to be written |
| `Verifying` | letting pass what holds, and throwing at the rest |
| `Sifting` | letting pass what holds, and dropping the rest |
| `Resolving` | putting the value in place of what stands for it |
| `TurnTaking` | running while it holds a turn of a guard |
| `Remembering` | answering again with what it answered before |
| `Forbidding` | answering that it is not allowed |
| `Belonging` | planted along with the entity it belongs to |

### Questions to a name

Each question has turned a name down before.

| Question | Turned down | Became |
| --- | --- | --- |
| Is it true wherever the object is used? | `BranchContents`, `ITestDatabase` | `LocationNotingContents`, `ITemporaryDatabase` |
| Would it be false for every other implementer? | `CommitStep`, `Blob` | `StoreCommit`, `AsBlob` |
| Does it say what sets the object apart? `Specialised` says only that something does. | `SpecialisedStores`, `PlainMemory()` | `ChangeStagingStores`, `StoreMemory()` |
| Is a noun in front what the object is made of, or keeps its data in? A `BlueprintMemory` reads as one that keeps blueprints. | `BlueprintMemory` | `ImprintedMemory` |
| Is every word meant literally, the [pillars](#names) aside? | `Vault`, `PatientCommitStep` | `Entities`, `RetryingCommit` |
| Is the adjective true of its noun? Conditions are translatable, and entities are read. | `TranslatableEntities`, `IndelibleAuthorScope` | `ConditionVerifyingEntities`, `DeletionForbiddingAuthorScope` |
| Does it say which kind of object it is? | `GivenPostCount`, `LabelsOfPost` | `GivenPostCountWarp`, `BelongingTags` |
| Does its noun belong to an interface it implements? | `AuthorScopes`, `IndexedEntities` | `AuthorScopeBundle`, `IndexedBodies` |
| Does it name all the object gives? | `AllStagedEntities` | `AllStoredStagedEntities` |
| Does it tell the object from what the object holds? | `EveryEntity`, a condition | `AlwaysTrue` |
| Does it say what the object is, its making and mechanism left to the code? | `HandWrittenPostCount`, `EntitiesByType` | `GivenPostCountWarp`, `AllEntities` |
| Does every word add something? | `FileEntityStore`, `RetryingCommitStep` | `FileStore`, `RetryingCommit` |
| Does it hold four words at most? | `PostgresFollowerCountByMemberWarp` | `PostgresFollowerCountWarp` |
| Does it answer "what?", read alone? | `plain`, `Plain()` | `identitiesAsMemory`, `StoreMemory()` |
| Does it answer what the signature leaves open? | `IMemory Memory(IMemory)` | `IMemory Imprinted(IMemory)` |
| Does it hold for every case it could be handed? A single case becomes a parameter. | `NamedAda` | `GreetingUser`, which is given the user |

## Patterns of the library

### Decorate and compose

Something new joins what the library already has: a decorator of a standing interface extends it, and a composition
assembles it. Whoever knows `IMemory` then knows this whole composition:

```csharp
new ScopedMemory(                // shows what its owner may see
    new RamMemory(               // keeps the entities of the shop, and the pictures of its posters
        warps,
        new EntityBlueprint<Order>(order => order.OrderId),
        new EntityBlueprint<Poster>(
            poster => poster.PosterId,
            new BlobFeature(contents)
        )
    ),
    warps,
    scopes
)
```

- Before a new interface, name the standing one whose access it gives: what reads and writes is an `IMemory`.
- Every type saved is one a reader need not learn. An object that no name fits is a sign that another one holds its
  work already.
- A smart wraps: its body is one constructor call, or one call to a method that wraps. OutcomeSmarts alone awaits what it extends and passes one call on. A smart that would answer by logic of its own is an object: `new IsStorable(text).Holds()`, `new EntityScope<Post>(scopes).CanWrite(post)`.
- What a memory does for one entity beyond storing it is a feature of that entity's blueprint (`IFeature`): `BlobFeature`, `SeldomWrittenFeature`. A new option of a memory looks there before it adds a constructor parameter.
- A feature has a smart that hands it to the blueprint of its entity: `.SeldomWritten()`, `.WithBlobs(contents)`. The array of features in the constructor stays beside it.
- A blueprint and a feature set a memory up: they decorate its stores and its memory, and answer nothing at run time. What runs is the work of the store they decorate: the store of a seldom written entity counts its own commits.
- A decorator, a scope or a test fixture that a second project would write again stands once, in the library or in
  `tests/Apia.Test.Shared`: `CommitDelayingMemorizing`, `OwnerScopes`, `ChangeForbiddingScopes`, and the fresh memories of
  every backend in `Apia.Test.Shared.Backends`. A project keeps what speaks its own domain.

### Envelope

Forwarding lives in an `XEnvelope` base class. The class that wears it says what it is.

```csharp
public abstract class ConditionEnvelope<T>(Func<Expression<Func<T, bool>>> inner) : ICondition<T>
{
    public ConditionEnvelope(ICondition<T> inner) : this(inner.Statement) { }

    public Expression<Func<T, bool>> Statement() => inner();
}

public sealed class IsLiked() : ConditionEnvelope<Post>(() => post => post.LikeCount > 0);
```

- Every interface has its envelope beside it: `IStore` has `StoreEnvelope`, `IRoutes` has `RoutesEnvelope`.
- A class wears the envelope by default, in `src`, `tests` and `examples` alike. It hands a composed object or a
  lambda to the constructor, forwards nothing itself, and keeps its helpers private and static: `StoredContent`,
  `TimelineRoutes`.
- An envelope takes a lambda for each member, or its interface. A decorator hands on the members it leaves alone:
  `EntitiesEnvelope<T>(inner.Entity, inner.All, …)`, as
  `src/Apia/Memory/Entities/ConditionVerifyingEntities.cs` does.
- A lambda states no generic member. So a class whose interface has one, such as `IRecall` or `IStores`, implements it
  by itself ([ADR-0058](adr/0058-a-class-wears-the-envelope-of-its-interface.md)).
- `IGuard` has a class that takes the lambda, so every other guard wears the envelope:
  `GuardEnvelope(new LambdaGuard(async work => …))`, as `src/Apia.File/JoinedGuard.cs` does.
- An envelope is cheap to call and dearer to make. One that every read would make anew is made once and kept:
  `src/Apia/Memory/AsRecall.cs`.
- On a path every read takes, the lambda leaves the work unwrapped: `LambdaPairGuard` in
  `src/Apia/Memory/Store/ProcessGuard.cs`.
- The scopes of an entity state their rule once, as an expression, where it holds for reading, saving and removing:
  `ScopesEnvelope(new EntityScopes<Post>(post => post.AuthorId == authorId))`.
- A bundle lists its scopes flat, and the first that covers an entity decides:
  `ScopesEnvelope(new AuthorScopes(userId), new CommenterScopes(userId))`.

### A shared parameter becomes a decorator

A parameter that several types only hand on marks a missing decorator. The decorator takes it and stands around the
finished composition, so everything inside is made without it:

```csharp
new WarpedMemory(                // answers queries through the warps
    warps,
    blueprint.Memory(            // adds what the features of the entities bring
        identitiesAsMemory(blueprint.Identities())
    )
)
```

- Where the order of two decorators decides what a caller may see, the library composes it, and the doc comment names
  the order: `ScopedMemory` lays `WarpedMemory` around what its scopes let through
  ([ADR-0037](adr/0037-warps-stand-around-a-memory.md)).
- A memory is scoped by itself, `memory.Scoped(scopes)`, and takes its warps along. `ScopedMemory` is for a memory that
  is handed warps of its own ([ADR-0051](adr/0051-a-memory-scopes-itself-and-takes-its-warps-along.md)).

### The constructor takes what stays

An object takes what it works with in its constructor. A member takes what differs from call to call:

```csharp
new AuthorScope(authorId)
    .CanRead(post)
```

- A type parameter that only carries such a value through other types goes with it: `IScope<T>`, `IScopes`,
  `ScopedMemory`.
- Objects that work with values of different types then stand in one composition: a scope by owner id beside a scope by
  username ([ADR-0036](adr/0036-a-scope-carries-what-it-decides-by.md)).

### A member takes only what it uses

A member is handed the one thing it uses, ready to use. A warp takes the condition of its results:

```csharp
public IAsyncEnumerable<Post> Results(AllPostsQuery query, IRecall recall, ICondition<Post> condition) =>
    store.Entities<Post>().Matching(
        condition.Statement()
    );
```

- A collection handed over for one of its entries is replaced by that entry.

### Data does its own work

The object that holds the data does the work on it. The staged changes of a branch write themselves:

```csharp
var changes = staged.Changes(stores);
var writes = changes.Writes();
await changes.Apply();
```

- An object that is only made from another to act in its place goes, and the first one gains the method.

### One composition for every backend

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

### Query

- A query is a class that wears `AggregateQueryEnvelope` or `ProjectionQueryEnvelope`, and its name ends in `Query`.
- A warp's name ends in `Warp`: `GivenPostCountWarp`.
- A query keeps the values it asks with private. A query that a warp answers hands them as a record named `Terms`,
  nested in the query, to the `TermedAggregateQuery` or `TermedProjectionQuery` it is made of:
  `tests/Apia.Tests/Query/LatestPostsQuery.cs`. A query without a warp needs no terms and stays a lambda.
- A query that a warp answers and that asks with no values hands an empty `Terms`: `AllPostsQuery`.
- A warp wears `AggregateWarpEnvelope` or `ProjectionWarpEnvelope`, made for the `Terms` of its query:
  `NarrowFirstPostsWarp`, `GivenAllPostsWarp`. It names those `Terms`; only an abstract warp leaves them open as a
  type parameter. It narrows every entity it reads past its recall, its results included and ahead of any limit, by the
  scopes it is handed: `new IsInScope<Post>(scopes)`. Where it asks for an entity whose scope states no condition, the
  query answers itself.

## Patterns of an application

### Use case

The body shows the whole flow: what it reads, what it refuses, what it saves and where it commits.

```csharp
public sealed class PostTagging(IMemorizing memorizing)
    : UseCaseEnvelope<PostTagging.Wish, OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var known = await branch.Recall()
            .Entities<Post>()
            .Entity(wish.PostId)
            .Match(post => true, _ => false);
        var labelled = !string.IsNullOrWhiteSpace(wish.Label);
        var tag = NewTag(wish);
        return await answer.Require(known, () => new NoSuchPost(wish.PostId))
            .Require(labelled, () => new Unacceptable("A tag needs a label."))
            .Then(async () =>
            {
                await branch.Save(tag);
                return await branch.Commit() is { Value: Stale stale } ? stale : tag;
            });
    })
{
    /// <summary>A person's wish to label one of their posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId, string Label);
}
```

- A reader follows the use case from the body alone: one line for each step that matters, and a well-named method for
  the detail of a step.
- The request is a nested record named `Wish`.
- A use case that writes states what it requires, with `Require` for each requirement, and then what it does, with
  `Then`, whose body saves or deletes, commits and answers. `UseCaseEnvelope` hands it the `IAnswer` for that.
- A requirement is stated in the affirmative: `known`, `Acceptable(wish)`. One that awaits is named in a variable above
  the chain, since an expression carries one await.
- The first requirement that fails answers with its refusal and the body of `Then` stays unrun, so the memory is as it
  was. A test holds each refusal to that.
- A use case that writes reads through its branch alone, so one reading of it shows what the commit protects. A
  read that a decision rests on goes by id through the recall of the branch, so the commit protects it. A read of
  another context's entity goes the same way, for an application keeps one memory and a bounded context is a scope over
  it (README, Modelling): `examples/SocialNetwork/SocialGraph/UseCases/Follows/Creation/FollowCreation.cs`.
- What many may change at once is an entity for each event or each unit. A query counts them. A like is a `Like`, where
  `post with { Likes = post.Likes + 1 }` stood. APIA7001 warns of the latter
  ([ADR-0062](adr/0062-the-package-warns-of-a-hot-entity.md)).
- A bounded context is a memory scoped, `memory.Scoped(new DiscussionScopes())`, whose scopes let its use cases save and remove their own entities and read
  every other one: `examples/SocialNetwork/UseCases/ContextScopes.cs`. An entity kept in another system gets a store
  of its own in the one memory.
- `OwnedUseCase` runs a use case in a memory scoped to the person who wishes it, so whatever another person owns reads
  as missing. One `OwnerScopes` per entity names the owner:
  `new OwnerScopes<Post>(post => post.OwnerId, ownerId)`.
- An application declares two interfaces of its own, `IUseCase` and the `IAnswer` a use case is handed. A step that
  several use cases take is a private method in each.
- A use case whose commit goes stale runs once more, decided afresh on a fresh branch with fresh scopes, and answers
  as that run does; a second stale commit answers the refusal. A decorator around the whole run does it, so the body
  stays one flow: `memory.ScopedUseCase(…).RetryingOnStale()` in `examples/ResourcePlanning`.

### Reading

- A read goes through the entities: `recall.Entities<Post>().Entity(id)`, `.All()`,
  `.Matching(post => post.TimelineId == timelineId)`. `EntitySmarts` gives the entities of a branch and of a memory the
  same way: `branch.Entities<Post>()` is a `BranchEntities<Post>`.
- An aggregate query is asked of a branch or a memory: `branch.Aggregate(new TagsByPostsQuery(postIds))` is a
  `BranchAggregate`. A projection is asked of a recall: `branch.Recall().Projection(…)`.

### Folders

The folders are the entities of the problem domain, and each name says what the folder holds.

```text
UseCases/
├── IUseCase, UseCaseEnvelope, AsUseCase                the shape of a use case
├── IAnswer, AnswerEnvelope, UnrefusedAnswer, RefusedAnswer
│                                                       what a use case requires before it acts
├── OwnedUseCase, UseCaseSmarts                         a use case in the memory of the person who wishes it
├── Deleted, Unacceptable                               outcomes that every entity shares
├── Images/
│   ├── Image, ImageIdentity, NoSuchImage
│   └── ByPost/             ImageByPost
├── Videos/
│   ├── Video, VideoIdentity, NoSuchVideo
│   └── ByPost/             VideoByPost
├── Posts/
│   ├── Post, PostKind, PostContent, ContentKind, PostIdentity, NoSuchPost
│   ├── TaggedByOwner/      TaggedPostsByOwner, TaggedPostsQuery
│   ├── ByTimeline/         PostsByTimeline
│   ├── Deletion/           PostDeletion
│   ├── Tagging/            PostTagging
│   └── SharedQueries/      PostsAndLabelsQuery, PostAndLabels, PostsByTimelineQuery, UnshownContentsQuery
├── Timelines/
│   ├── Timeline, TimelineIdentity, NoSuchTimeline
│   ├── ByOwner/            TimelinesByOwner
│   ├── Creation/           TimelineCreation
│   ├── Deletion/           TimelineDeletion
│   ├── ImagePosting/       TimelineImagePosting
│   ├── Posting/            TimelinePosting
│   ├── Reposting/          TimelineReposting
│   └── VideoPosting/       TimelineVideoPosting
└── Tags/
    ├── Tag, TagIdentity
    └── SharedQueries/      TagsByPostsQuery
```

- `UseCases` holds a folder for each entity, named in the plural. What every use case shares stands in `UseCases`
  itself.
- An entity's folder holds its record, its identity, whose name ends in `Identity`, and its outcomes.
- Each use case stands in a folder below, named for what it does there, the entity left to the folder above.
- A use case that changes something is named for what it does, the entity first: `TimelineCreation`, `PostTagging`. One
  that reads is named for what it hands back and by what: `PostsByTimeline`, `TimelinesByOwner`.
- A query that one use case asks stands beside it. `SharedQueries` holds the ones several use cases ask, with their
  result types.

## Tests

- A test class is named after the class it tests, `PostgresStoreTests` for `PostgresStore`. A suite that drives an
  interface across every backend, or holds a surface to its promises, is named for what it holds to.
- A test class holds tests only, and a test asserts once. A private static helper, a private type nested in the class and
  a private constant stand beside the tests.
- A helper that asserts counts as an assertion at each call, and so does `Assert.Multiple` beside the assertions it holds.
  An assertion whose value another assertion compares leads up to it: `Assert.Equal(message, Assert.Throws<…>(…).Message)`
  asserts once. A `Verify` method of the Roslyn testing packages is an assertion.
- A new test fails against the old code.
- The whole suite runs against a real Postgres, with nothing skipped.
- A type made for tests stands by what it is: an entity in `Entities`, a query's result beside the query.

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

- A method, an accessor, a local function and a lambda hold one return statement. A conditional, a switch expression or
  a `Match` chooses the value, one line for each case. Where a `try`, a loop or a `catch` finds it, a local carries it
  to the return.
- An iterator yields where its elements come from, in as many places as it streams from. `KeyedStaging` yields a staged
  save, a stored entity and the staged saves left at the end; joining them in one `yield return` made a stream for each
  element and cost a tenth more ([ADR-0041](adr/0041-a-read-streams-entities-in-the-order-of-their-ids.md)).
- An expression carries one await. `OutcomeSmarts` chains and matches what is still on its way:
  `await recall.Entities<Post>().Entity(id).Match(post => post.OwnerId == ownerId, _ => false)`.
- A union is spelled once, where it is declared. Where `Match` cannot infer its result from its cases, a conditional
  takes its place and is typed by its target: `await branch.Commit() is { Value: Stale stale } ? stale : tag`.
- Long blocks break into well-named private static methods, and control flow stays flat.
- A local is declared where it is read twice, or where its value cannot stand where it is read: in a lambda, a loop, a
  `try` or a `lock`, behind a step it would overtake, converted by its declared type, or awaited where another await
  stands. A local declared only to say once what its value is goes, and its value stands where it is read: APIA3002
  warns of it.
- A lambda parameter that nothing reads is `_`, and a file states the usings it needs.
- An arm of a `Match` that answers `true` is named for its case, for it is the fact asked about:
  `.Match(_ => false, stale => true)`.

### Layout

- A line holds one step, whatever its length:
  - A call behind the first of its chain begins a line, unless it follows a closing line.
  - Where a call holds a call that takes arguments, each of its arguments begins a line.
  - A body of more than one step begins on the line under its `=>`, and the source of a `foreach` under its `in`.
  - A call without arguments, a target-typed `new(…)` and a lambda holding one call count as values.
- A closing parenthesis stands level with the line that opened its pair. Where a pair spans lines, the `)` begins a line
  of its own, behind at most the other closing signs of the same level, and what lies between stands one level deeper.
- A call follows the closing line before it: where a line begins with closing signs and holds nothing else, the next
  `.` stands behind them, `).Plant(memory);`.
- A broken chain keeps one step on its first line, a name with its first call or a construction by itself. Every further
  call has a line of its own, one level under that line, or follows the closing line there.
- A broken conditional keeps its condition on the first line, and `?` and `:` each begin a line one level deeper; two
  levels where the condition is a broken chain.
- A broken expression body ends its signature line with `=>`, or with `=> await` where the body awaits, and the
  expression begins the next line.

```csharp
public async Task<bool> Includes(Guid id) => await
    recall.Entities<Post>().Entity(id)
        .Match(post => post.OwnerId == ownerId, _ => false);
```

```csharp
await recall
    .Aggregate(
        new PostsAndLabelsQuery(
            new TaggedPostsQuery(wish.OwnerId, wish.Label)
        )
    ).ToListAsync()
```

## Prose

[`docs/writing.md`](writing.md) holds the rules, the form and the limit of every text: doc comment, commit message,
issue, pull request, ADR, README and an entry in a standing document. `scripts/prose-check` and APIA4008 hold the build
to it.

- A sentence carries one statement and twenty-five words at most, in the affirmative. Where an excluded half carries
  information, it is a fact of its own: "A record, where the other outcomes are record structs". A quotation keeps its
  source's words.
- The simple word wins, and an example takes the place of an explanation.
- A doc comment is one sentence. It says what the object is, in the words of its name, and adds one behaviour at
  most: the one a caller would expect otherwise. It leaves the parameters out, for the signature shows them.

  | Object | A comment that lists what it is given | A comment that says what it is |
  | --- | --- | --- |
  | `TermedProjectionQuery` | A projection query asked with the given terms, answering as the given function does and handing the terms to a warp made for them. | A projection query with terms, which answers by itself or through a warp made for the same terms. |
  | `ScopedWarps` | The given warps, each handed the given scopes after the ones it is asked within; a query answers by itself where its warp asks for an entity whose scope states no condition. | Warps that answer within the given scopes; where a scope states no condition, the query answers. |

- Someone who has this one object before them, and knows none of its callers, understands every word:

  | Object | A comment that needs the flow | A comment that describes the object |
  | --- | --- | --- |
  | `AllStoredStagedEntities` | The entities a branch's recall reads: each one's staging over what its store holds. | The stored entities with the staged changes applied. |
  | `EmptyWarps` | Warps holding nothing yet: the start of every composition. | Warps that answer no query. |
  | `IFileChangeSet.Discard` | Deletes the files of the change set; a failed commit calls it. | Deletes the files of the change set and leaves every other as it stands. |

- A doc comment describes its object from outside. What runs inside it, who uses it and what comes before or after
  stay out. The reason a step needs stands in the body, as a `//` at that step:

  | Object | Forbidden | Became |
  | --- | --- | --- |
  | `Revision<T>` | The state of all entities T; every commit that writes one renews it. | The state of all entities. |
  | `Erasure` | Bytes of a file that no index names any longer, overwritten with spaces once the readers of the states that named them have finished. | Bytes of a file to be overwritten, and the readers they wait for. |
  | `None` | …the entity type of an identity, a store or a scope, the query type of a warp. | The answer of a lookup that found nothing, naming what it was about. |

- The title of an issue is an order and begins with its verb: "Add a dotnet template that sets up a use case"
  stands for "A new project starts with a use case".
- An issue states its situation, then `## Why`, `## Wish` and `## Done when`. A pull request states `## What`,
  `## Why` and `## Verified`. An ADR states `## Decision`, `## Why`, `## Consequences` and `## Rejected`.
- A special case stands in its ADR, and every other text links there. Advice on how to use the library stands in the
  [README](../README.md).

## Working on a change

- A pattern or a bad spot that is pointed out is applied to every place, and written down here and in `claude.md`.
- A crash found on the way is fixed in the same change.
- A problem found on the way is solved in the change at hand. A new issue is filed when the user asks for one.
- A report asks as a decision only what the user has to choose, with the choices. What is settled, chosen already or a limit stands as a note.
- A decision asked of the user opens with why we do the work, whether we reach that goal, and where we fall short. The choices follow.
- A grilling asks one question a round, with a recommendation, and waits for the answer.
- A question that rests on an ADR or another doc quotes the passage it rests on.
- An answer to the user gives the essential in a few short sentences of everyday words, and more on request. It follows `docs/writing.md`, in German as in English.
- A new shape of code is shown as a short snippet, and building starts after the user's yes. An agreed design is built as agreed, and a reason to change it goes to the user first.
- A brief to a subagent names the goal, the limits and the rules, and leaves the solution open. Work that changes an interface comes back as a sketch first.
- A rule, a correction or a preference of the user is written into the repo, in the file it belongs to. The memory of an agent stays empty.
- The External Memory Pattern as the user tells it is the target, and the code lags behind it. Where the two differ, a report names a gap in the code.
- Apia is in alpha and runs in no production database, so a change takes the better stored format without a migration.
- A finished change is checked out, detached, in the main checkout, where the user reads it in Rider, and is pushed after they have looked. Where the main checkout holds uncommitted changes, the agent asks first.
- Reading the state of the machine beyond the project, such as the battery, power settings or processes, waits for the user's yes. The project, its builds, its tests and its Postgres stay free.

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
