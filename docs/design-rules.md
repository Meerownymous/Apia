# Design rules and patterns

The rules the code of this repo is held to, with the analyzer that checks each. `claude.md` words them for agents,
so a change to a rule changes both files.

## What has an analyzer

`Apia.Rules` runs on every project, itself and its tests excepted.

| ID | Build | Rule |
| --- | --- | --- |
| APIA1001 | fails | A static class holds extension methods. |
| APIA1002 | fails | A class implements at most one interface. |
| APIA1003 | fails | A class implements an interface; a record that only carries values passes. |
| APIA1004 | fails | An interface stands alone, with no base interface. |
| APIA1005 | fails | An interface member is declared without a body. |
| APIA1006 | fails | An interface declares members. |
| APIA1007 | fails | Types and members are public or private. |
| APIA1008 | warns | A type carries data or behaviour. |
| APIA1009 | warns | A record is pure data. |
| APIA1010 | fails | No getters: a public member is one an interface defines, and an interface declares no property. |
| APIA1011 | fails | A record holds values: no member of it is an interface of the code, directly or as an element. |
| APIA2001 | fails | A `)` stands level with the line that opened its pair. |
| APIA2002 | warns | A broken chain gives every call behind its first step a line of its own, one level deeper. |
| APIA2003 | warns | A broken conditional begins a line with `?` and with `:`. |
| APIA2004 | warns | A broken expression body begins below its `=>`, and `await` stands beside the arrow. |
| APIA2005 | warns | A line holds one step. |
| APIA3001 | warns | A method, accessor, local function or lambda holds one return statement. |

Every rule below this table is held by review.

## Patterns

### Envelope

Forwarding lives in an `XEnvelope` base class. The class that wears it says what it is.

```csharp
public abstract class IdentityEnvelope<TEntity> : IIdentity<TEntity>
{
    private readonly Func<TEntity, Guid> inner;

    public IdentityEnvelope(Func<TEntity, Guid> inner) => this.inner = inner;

    public IdentityEnvelope(IIdentity<TEntity> inner) : this(inner.Of) { }

    public Guid Of(TEntity entity) => inner(entity);
}

public sealed class PostIdentity() : IdentityEnvelope<Post>(entity => entity.PostId);
```

- Every interface has its envelope beside it: `IStore` has `StoreEnvelope`, `IRoutes` has `RoutesEnvelope`.
- A class that fits an envelope wears it, in `src`, `tests` and `examples` alike. A class whose one member a lambda
  states wears the envelope with that lambda, its helpers private and static: `StoredContent`, `TimelineRoutes`.
- A class that wears an envelope hands a composed object or a lambda to its constructor and forwards nothing itself.
- An envelope of one member takes a lambda, and the interface as well. A larger envelope takes the object.
- The constructor is public over a private field, since a primary constructor of an abstract class is protected.
- `AsX` turns a lambda into an `X` where a class of its own has nothing to name.

### Use case

The body shows the whole flow: what it reads, what it refuses, what it saves and where it commits.

```csharp
public sealed class PostTagging(IBranches branches)
    : UseCaseEnvelope<PostTagging.Wish, OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = branches.Branch();
        var known = await branch.Recall()
            .Entity<Post>(wish.PostId)
            .Match(_ => true, _ => false);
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

- One line for each step that matters. A reader follows the use case from the body alone.
- A well-named method carries the detail of a step and does the one thing its name says.
- A use case that writes states what it requires and then what it does: `Require` for each requirement, then `Then`,
  whose body saves or deletes, commits and answers.
- A requirement is stated in the affirmative: `known`, `labelled`, `titled`, `acceptable`. One that takes a call is named
  in a variable above the chain.
- The first requirement that fails answers with its refusal and the body of `Then` stays unrun, so the memory is as it
  was, and a test holds each refusal to that.
- `UseCaseEnvelope` hands the body its `IAnswer`.

### Folders of an application

The folders are the entities of the problem domain, and each name says what the folder or file holds.

```text
UseCases/
├── IUseCase, UseCaseEnvelope, AsUseCase     the shape of a use case
├── IAnswer, OpenAnswer, RefusedAnswer       what a use case requires before it acts
├── OwnedUseCase                             a use case in the memory of the person who wishes it
├── Deleted, Unacceptable                    outcomes that every entity shares
├── Photos/
│   ├── Photo, NoSuchPhoto
│   └── ByPost/             PhotoByPost
├── Posts/
│   ├── Post, PostKind, PostIdentity, NoSuchPost
│   ├── ByOwnerAndTag/      PostsByOwnerAndTag, PostsByOwnerAndTagQuery
│   ├── ByTimeline/         PostsByTimeline
│   ├── Deletion/           PostDeletion
│   ├── Tagging/            PostTagging
│   └── SharedQueries/      PostsAndLabelsQuery, PostAndLabels, TimelinePostsQuery
├── Timelines/
│   ├── Timeline, TimelineIdentity, NoSuchTimeline
│   ├── ByOwner/            TimelinesByOwner
│   ├── Creation/           TimelineCreation
│   ├── Deletion/           TimelineDeletion
│   ├── PhotoPosting/       TimelinePhotoPosting
│   └── Posting/            TimelinePosting
└── Tags/
    ├── Tag, TagIdentity
    └── SharedQueries/      TagsOfPostsQuery
```

- `UseCases` holds a folder for each entity of the problem domain, named in the plural: `Timelines`, `Posts`, `Tags`. What every use case shares stands in `UseCases` itself. `examples/Timelines/UseCases` shows it.
- An entity's folder holds its record, its identity and its outcomes directly: `Posts/Post.cs`, `Posts/PostIdentity.cs`, `Posts/NoSuchPost.cs`.
- An application declares no interface of its own besides `IUseCase` and the `IAnswer` a use case is handed, so its reader learns Apia's interfaces and these two. A step that several use cases take is a private method in each. A read that a decision rests on goes by id through the recall of the branch, so the commit protects it.
- `OwnedUseCase` runs a use case in a memory scoped to the person who wishes it, so whatever another person owns reads as missing and the use case answers it as unknown. One `OwnerScope` per entity type names the owner: `new OwnerScope<Post>(post => post.OwnerId, ownerId)`.
- Each use case stands in a folder below, named for what it does there, the entity left to the folder above: `Posts/Tagging/PostTagging.cs`, `Posts/ByOwnerAndTag/PostsByOwnerAndTag.cs`. The queries it alone asks stand beside it.
- A folder's name says what it holds. `SharedQueries` holds the queries that several use cases ask, with their result types.
- The class of a use case holds its request as a nested record named `Wish`: `PostTagging` is asked with `PostTagging.Wish`.
- A use case that changes something is named for what it does, the entity first: `TimelineCreation`, `PostTagging`. A use case that reads is named for what it hands back and by what: `PostsByTimeline`, `TimelinesByOwner`.
- A query ends in `Query`: `PostsByOwnerAndTagQuery`, `PostsAndLabelsQuery`. A class that identifies an entity ends in `Identity`: `PostIdentity`.

### One return

A method holds one return statement.

- A conditional expression, a switch expression or a `Match` chooses the value, one line for each case.
- Where a `try`, a loop or a `catch` finds the value, a local carries it to the return.

### One await

An expression carries one await. `OutcomeSmarts` chains and matches what is still on its way:
`await recall.Entity<Post>(id).Match(post => post.OwnerId == ownerId, _ => false)`.

### Union types

A union is spelled once, where it is declared. `Match` infers its result from its cases; where the two cases share
no type, a conditional takes its place and is typed by its target:
`await branch.Commit() is { Value: Stale stale } ? stale : tag`.

### Reading entities

- `EntitySmarts` reads the entities of one type from a recall, a branch or a memory in one call, and is the preferred way
  to read: `recall.Entity<Post>(id)`, `recall.All<Post>()`,
  `recall.Matching<Post>(post => post.TimelineId == timelineId)`.
- `Entities<T>()` serves where the entities themselves are handed on or wrapped.

### Query

- A query is a class that wears `AggregateQueryEnvelope` or `ProjectionQueryEnvelope`.
- A query keeps the values it asks with private. For its warps it nests a `WarpEnvelope` that hands them over:
  `tests/Apia.Tests/Query/LatestPostsQuery.cs`.
- `QuerySmarts` asks a query of a branch or a memory in one call: `branch.Aggregate(new TagsOfPostsQuery(postIds))`, and
  `Projection` likewise.
- A query that one use case asks stands in that use case's folder; one that several ask stands in the entity's `SharedQueries`.

### Extending the picture

Something new joins the picture the library already has: a decorator of a standing interface extends it, and a
composition assembles it. Whoever knows `IMemory` then knows this whole composition:

```csharp
new ScopedMemory(                // shows what its owner may see
    new RamMemory(               // keeps the types of the shop, and the pictures of its posters
        warps,
        new Blueprint<Order>(order => order.OrderId),
        new Blueprint<Poster>(
            poster => poster.PosterId,
            new BlobFeature(contents)
        )
    ),
    warps,
    scopes
)
```

- Before a new interface, name the standing one whose access it gives: what reads and writes is an `IMemory`.
- Every type saved is one a reader need not learn.
- An object that no name fits is a sign that the picture holds its work already.

### Adding once around

A parameter that several types only hand on marks a missing decorator. The decorator takes it and stands around the
finished composition, so everything inside is made without it:

```csharp
new WarpedMemory(                // answers queries through the warps
    warps,
    types.Memory(                // adds what the features of the types bring
        plain(types.Identities())
    )
)
```

- Where the order of two decorators decides what a caller may see, the library composes it, and the doc comment of the
  decorator names the order: `ScopedMemory` lays `WarpedMemory` around what its scopes let through, with warps held to
  those scopes ([ADR-0037](adr/0037-warps-stand-around-a-memory.md)).

### A value in its object

An object takes what it works with in its constructor. A member takes what differs from call to call:

```csharp
public sealed class ConditionedAuthorScope(Guid authorId) : IScope<Post>
{
    public bool Includes(Post entity) => entity.AuthorId == authorId;
}
```

- A type parameter that only carries a value through other types goes with it: `IScope<T>`, `IScopes`, `ScopedMemory`.
- Objects that work with values of different types then stand in one composition: a scope by owner id beside a scope by
  username ([ADR-0036](adr/0036-a-scope-carries-what-it-decides-by.md)).

### Handed what it uses

A member is handed the one thing it uses, ready to use. A warp takes the condition of its results:

```csharp
public IAsyncEnumerable<Post> Results(AllPostsQuery query, IRecall recall, ICondition<Post> condition) =>
    store.Matching<Post>(
        condition.Statement()
    );
```

- A collection handed over for one of its entries is replaced by that entry.

### Acting by itself

The object that holds the data does the work on it. The staged changes of a branch write themselves:

```csharp
var changes = staged.Changes(stores);
var writes = changes.Writes();
await changes.Apply();
```

- An object that is only made from another to act in its place goes, and the first one gains the method.

### One composition for every backend

The memory of every backend is composed of the same shared parts. A backend brings its stores and its commit step:

```csharp
new AsMemory(
    new AsRecall(
        new AllStoredEntities(stores)
    ),
    new StoreBranches(
        stores,
        identities,
        step
    )
)
```

`BlueprintMemory` stands around it: it states the identities of the types, adds their features and answers queries
through the warps.

### Decorator, Empty and Smarts

- Behaviour is added by composing small objects.
- A decorator keeps the number of its interface: `IdentitiesWith`, `WarpsWithProjection`, `ScopesWith`.
- The empty root of a chain is named `Empty`: `EmptyIdentities`, `EmptyWarps`, `EmptyScopes`.
- An extension class is a Smarts, named in the singular for the one thing it composes: `IdentitySmarts`.
- A smart wraps: its body is one constructor call, or one call to a method that wraps.

### Private nested helper

A helper that one class alone uses, and whose object stays inside it, is a private type nested in that class:
`PostTagging` holds its `TagIdentityFromPostAndLabel`.

### Scenario

A test starts from entities planted into the memory.

```csharp
await new Seed<Timeline>(
    travel,
    new PostOfTimeline(
        "Café Central",
        new LabelsOfPost("vienna")
    )
)
    .Plant(memory);
```

- What belongs to an entity is handed to its seed as `IBelonging<T>`, so the test shows the whole situation.
- A situation that comes up often is a class wearing `PlantableEnvelope`.
- A use case runs in a test where it is the thing under test.

## Objects

- Every object carries data or behaviour. An outcome carries what it is about: `Deleted(Id)`, `NotFound(Id)`,
  `None(Sought)`, `Committed(Changes)`.
- A record is pure data. Whatever has behaviour is a class.
- A record holds values. An interface of the code stands for an object with behaviour, so a record holds none, directly
  or as an element; the interfaces of the System namespaces, the read-only collections among them, pass as values.
  `Reads` holds an `IReadOnlyDictionary<Guid, Guid>` and an `IReadOnlyCollection<Guid>`.
- A class implements one interface, and its public methods are the ones of that interface.
- An interface has five methods at most, each documented there.
- A class declares four private fields at most; its constants and the parameters of its primary constructor stand
  beside them. What it holds beyond that, it composes into an object of its own.
- A constructor composes and runs no code: it stores what it is given and wraps it in new objects. A call, a
  computation or a check happens on first use, as `ReadIds` defers its set.
- The library keeps few interfaces. `src/Apia` holds only interfaces that every backend shares.
- Objects have behaviour in place of getters and setters. Constructors, overrides, tests, extension methods and the
  values of a record are the public members beside those an interface defines.
- Static code is limited to private helpers and to extension methods.
- Null stays at the border of a third-party API. Elsewhere an outcome is a `OneOf`, answered with `Match`.
- Generic parameters go without `where T : notnull`, unless a third-party API demands it.
- Reflection is limited to type inspection.

## Names

- An object's name says what it is. `Handler`, `Producer` and `Factory` are avoided.
- An interface is named for how it behaves, a class for what is special about it: `StoreCommitStep` over
  `ICommitStep`.
- A method that returns something is a noun, a `bool` method states a fact, an action is a verb.
- A condition is named as the fact it states about an entity: `AlwaysTrue`, `IsInScope`, `HoldsByValue`.
- A namespace is named for its folder.

## Code shape

- A variable is declared where it is used twice, or where it names a step of a flow.
- Long blocks break into well-named private methods, and control flow stays flat.
- A lambda parameter that nothing reads is `_`, and a file states the usings it needs.
- A line holds one step, whatever its length. A call behind the first of its chain begins a line. Where a call holds a call that takes arguments, each of its arguments begins a line. A body of more than one step begins on the line under its `=>`, and the source of a `foreach` on the line under its `in`. A call without arguments, a target-typed `new(…)` and a lambda holding one call count as values. APIA2005 warns.
- A broken fluent chain keeps one step on its first line, a name with its first call or a construction by itself, and gives every further call a line of its own, one level under that line.
- A broken conditional keeps its condition on the first line, and `?` and `:` each begin a line one level deeper; two levels deeper where the condition is a broken chain.
- A broken expression-bodied member ends its signature line with `=>`, with `=> await` where the body awaits, and the expression begins the next line.

```csharp
public async Task<bool> Includes(Guid id) => await
    recall.Entity<Post>(id)
        .Match(post => post.OwnerId == ownerId, _ => false);
```

```csharp
await recall
    .Aggregate(
        new PostsAndLabelsQuery(
            new PostsByOwnerAndTagQuery(wish.OwnerId, wish.Label)
        )
    )
    .ToListAsync()
```

## Tests

- A test class is named after the class it tests and holds tests only.
- One assert per test.
- A new test fails against the old code.
- The whole suite runs against a real Postgres, with nothing skipped.

## Prose

- A sentence states a fact in the affirmative.
- A doc comment is one sentence where one will do, and describes an object by what it does for its caller.

## Working on a change

- A pattern or a bad spot that is pointed out is applied to every place, and written down here and in `claude.md`.
- A crash found on the way is fixed in the same change.
