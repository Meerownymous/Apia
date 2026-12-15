# Apia

A storage abstraction for .NET 9. A use case is written against `IMemory`, and the composition picks the
backend: RAM, files or Postgres.

A memory has two sides. A reading use case gets `IRecall`, a writing use case gets `IBranches` and reads
through its branch ([ADR-0007](docs/adr/0007-writing-has-its-own-entry.md)).

```csharp
public interface IMemory
{
    IRecall   Recall();
    IBranches Branches();
}
```

## Reading

```csharp
public interface IRecall
{
    IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query);
    Task<T>             Projection<T>(IProjectionQuery<T> query);
    IEntities<T>        Entities<T>();
}

public interface IEntities<T>
{
    Task<OneOf<T, NotFound>> Entity(Guid id);
    IAsyncEnumerable<T>      All();
    IAsyncEnumerable<T>      Matching(params Expression<Func<T, bool>>[] conditions);
}
```

`Entity` answers `OneOf<T, NotFound>`, unpacked with `Match`. `Matching` streams the entities that meet
every condition. A condition is made of entity members, values, comparisons, `&&`, `||`, `!`, string
`Contains`/`StartsWith`/`EndsWith`, `Contains` over a collection, and `Any` over a member array asking such a
`Contains` of an item's `Guid` or `string`
([ADR-0016](docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md)): compute the rest before the read,
or give the query a warp. `All` reads every entity, so ask a query for anything large. Both stream ascending by id
on every backend ([ADR-0041](docs/adr/0041-a-read-streams-entities-in-the-order-of-their-ids.md)); a list shown in another order
is sorted by the use case.

`recall.Entity<User>(id)`, `recall.All<User>()` and `recall.Matching<User>(user => …)` read through the entities
in one call, and a branch and a memory take the same three. This is the preferred way to read.

```csharp
var greeting = await recall.Entity<User>(id).Match(
    user => $"Hello, {user.Username}",
    _    => "Nobody here by that id");
```

## Composing a memory

A memory is ready once constructed. It takes one blueprint for each entity, which names its id and
the features it has:

```csharp
var blobs = new BlobFeature(new FileContents("/var/lib/myapp/pictures"));

var memory = new FileMemory(
    "/var/lib/myapp",
    new EntityBlueprint<User>(user => user.UserId),
    new EntityBlueprint<Post>(post => post.PostId),
    new EntityBlueprint<Poster>(poster => poster.PosterId, blobs));
```

Every backend takes the same blueprints, and a class wearing `BlueprintEnvelope` joins them into one:

```csharp
public sealed class ShopBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<User>(user => user.UserId),
    new EntityBlueprint<Post>(post => post.PostId));

var prototype  = new RamMemory(new ShopBlueprint());
var onDisk     = new FileMemory("/var/lib/myapp", new ShopBlueprint());
var inPostgres = new PostgresMemory("Host=db;Database=app;Username=app;Password=…", new ShopBlueprint());
```

An identity written as a class wears `IdentityEnvelope<T>` and names the member that holds the id:
`public sealed class LikeIdentity() : IdentityEnvelope<Like>(like => like.LikeId)`. An id computed by hand is an
`AsIdentity<T>`, as in `new EntityBlueprint<Like>(new AsIdentity<Like>(like => Computed(like)))`. Ram and File take it as
it is; Postgres takes it with a document store of your own, below. Postgres reads the id member from the blueprint
([ADR-0031](docs/adr/0031-an-identity-reaches-a-backend-as-an-expression.md)).

### Indexes

Index every member a condition narrows by. The blueprint names the indexes of an entity beside its id, a member or
several together as an anonymous object, in the order of their columns:

```csharp
new EntityBlueprint<Follow>(
    follow => follow.FollowId,
    new EntityIndexes<Follow>(
        follow => follow.FollowedId,
        follow => new { follow.FollowerId, follow.FollowedId }));
```

A memory answers the same with an index or without it, and faster with it. Postgres lays each index out in its
table. Ram and File find the entities of an `==` or a `Contains` over an array or a list on the first member of an
index without reading the others; File finds the values of a member once for each state of its files and reads them
afresh after its log was taken in. An index that is no member of the entity throws `ArgumentException`
([ADR-0043](docs/adr/0043-an-index-stands-in-the-blueprint-beside-the-id.md)).

### Blobs

An entity with a `BlobFeature` carries raw data of any size. It is saved and read as `IBlob<T>`, under the id of its
details; `AsBlob<T>` makes one of the details and their raw data. The details are an entity of their own, read and
searched like every other, and a scope over them holds for their blobs:

```csharp
await branch.Save<IBlob<Poster>>(new AsBlob<Poster>(poster, new GivenContent(picture)));

var found = await recall.Entity<IBlob<Poster>>(poster.PosterId);
var nightly = recall.Matching<Poster>(each => each.Title == "Night");
```

A blob opens its raw data when it streams: where a commit replaced its details since it was read, it throws "Read the
blob again" ([ADR-0048](docs/adr/0048-a-blobs-details-are-an-entity.md)). Details saved by themselves keep the raw data
of their blob, and details deleted by themselves delete it. Several blobs hang on one entity through details that name
it, such as recordings that name their concert.

The raw data lies in the contents the feature names, wherever the memory keeps its entities: `RamContents`,
`FileContents`, `PostgresContents` or an `IContents` of your own, each entity in its own place or several in one. Raw
data under a location that no committed blob names is reached by nobody, so an object store serves as well. The
entities of one memory stay together, so a commit holds for all of them
([ADR-0033](docs/adr/0033-a-memory-is-composed-of-blueprints.md)).

Each memory over Postgres opens a pool of its own, so build one per process. An id derived by hand works on Ram
and File.

## Postgres

`new PostgresMemory(connection, blueprints)` configures Marten from the blueprints, creates and updates its
tables in Marten's default schema, and takes another schema as a second argument ahead of the blueprints. Make
one per process.

It lays out the indexes the blueprints name.

It runs on a pool of 20 connections with as many commits at once, and keeps 32 statements prepared. A
connection string naming `Maximum Pool Size` or `Max Auto Prepare` sets its own
([ADR-0027](docs/adr/0027-a-postgres-memory-is-composed-from-a-connection-string.md)).

A query that reads while it streams holds two connections, and the default pool carries 16 of those at once.
Gather the stream first, or name a wider pool.

Warps that read Postgres and added stores come with the connection string too. The warps are made of the Marten store
the memory composes, laid out from the blueprints for every entity a warp asks for in its `Bypasses`, and the added
stores keep their entities in the transaction of each commit:

```csharp
var inPostgres = new PostgresMemory(
    connection,
    "shop",
    documents => new EmptyWarps().With(new PostgresUserFeedWarp(documents)),
    new EmptyChangeStagingStores<IDocumentSession>().With(session => new AuditStore(session)),
    new ShopBlueprint());
```

Marten settings of your own take a document store and a guard:

```csharp
var inPostgres = new PostgresMemory(
    documentStore,
    new EmptyWarps(),
    new ProcessGuard(new SemaphoreSlim(20, 20)),
    new ShopBlueprint());
```

That store keeps each entity under the member its identity names, `options.Schema.For<Post>().Identity(post =>
post.PostId)`; the memory holds it to that at the first use of an entity and throws InvalidOperationException naming
the mapping where the store keeps the entity under another member or none. Lay out its indexes there; the indexes of
the blueprints serve the memory of a connection string. The guard admits as many commits at
once as its connection pool carries, and fewer where commits of one entity race
([ADR-0017](docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md)). Give its connection
string `Max Auto Prepare=32`, which made point reads 14 % faster and commits 6 % faster
([ADR-0021](docs/adr/0021-a-postgres-store-streams-and-saves-many-entities-at-once.md)).

## Queries

A query carries its own implementation. An aggregate yields many results, a projection one.

```csharp
public sealed class UserFeedQuery(Guid userId, int limit) : AggregateQueryEnvelope<UserPostSummary>(
    recall => ...
);

await foreach (var summary in memory.Aggregate(new UserFeedQuery(userId, 20)))
    Console.WriteLine(summary.Content);
```

The full query is [`tests/Apia.Tests/Query/UserFeedQuery.cs`](tests/Apia.Tests/Query/UserFeedQuery.cs). It runs
unchanged on every backend.

## Warps

The composition may give a backend a shorter way to a query's answer: a warp. A query keeps its values
private; one that a warp answers hands them as a record named `Terms`, nested in the query, and a warp is made
for those terms ([ADR-0046](docs/adr/0046-a-warp-is-made-for-the-terms-of-its-query.md)). A query that asks with
no values hands an empty `Terms`. A warp says which scopes it bypasses
([ADR-0018](docs/adr/0018-a-warp-says-which-scopes-it-bypasses.md)). A query without a warp runs its own
implementation.

```csharp
public sealed class UserFeedQuery(Guid userId, int limit) : AggregateQueryEnvelope<UserPostSummary>(
    new TermedAggregateQuery<UserFeedQuery.Terms, UserPostSummary>(
        new Terms(userId, limit),
        Feed
    )
)
{
    public sealed record Terms(Guid UserId, int Limit);

    private static IAsyncEnumerable<UserPostSummary> Feed(Terms terms, IRecall recall) => ...;
}

public sealed class PostgresUserFeedWarp(IDocumentStore store) : AggregateWarpEnvelope<UserFeedQuery.Terms, UserPostSummary>(
    (terms, recall, condition) => ...,
    scopes => scopes.Covers<User>() || scopes.Covers<Post>() || scopes.Covers<Comment>()
);

var memory = new PostgresMemory(
    connection,
    "shop",
    documents => new EmptyWarps().With(new PostgresUserFeedWarp(documents)),
    new ShopBlueprint());
```

A warp answers inside a scoped memory as well: an aggregate's results pass the scope's inclusion rule, and a
query whose warp reads a scoped entity past its recall answers through its own implementation there ([ADR-0006](docs/adr/0006-scopes-hold-for-warps.md)). An aggregate warp narrows by the
condition it is handed before any limit; behind a scope that states no condition for its results,
the query answers itself.

A warp answers as its query does, and is deterministic. A query it answered in a branch is asked again where another
commit wrote an entity the warp read through its recall or asks for in its `Bypasses`, so `Bypasses` asks for every
entity the warp reads past its recall ([ADR-0039](docs/adr/0039-a-query-its-warp-answers-is-a-question-too.md)).

An application's tests compose its warps into `AnswerVerifyingWarps`, which answers every warped question by
the query's own implementation as well and fails when the two answers differ or the warp
bypasses a scope without saying so.

## Branches

A branch is a unit of work. Its `Recall()` shows the staged changes over the committed state.

```csharp
public interface IBranch
{
    IRecall Recall();
    Task Save<T>(T entity);
    Task Delete<T>(Guid id);
    Guid Id<T>(T entity);
    Task<OneOf<Committed, Stale>> Commit();
}
```

```csharp
var branch = memory.Branches().Branch();
await branch.Save(post with { LikeCount = post.LikeCount + 1 });

await branch.Commit().Switch(
    committed => Log("saved"),
    stale     => Log(string.Join(", ", stale.Changes.Select(c => $"{c.Entity.Name} {c.Id}"))));
```

A commit is `Stale` when an entity the branch read by id has changed since, an id it read as empty now holds one, or a
stream through `All` or `Matching` or a query, answered by itself or its warp, would now answer differently;
`stale.Answers` names each such question by its query, and `stale.AnswerChanged(query)` tells whether it is this one.
The commit asks a question again only where another commit wrote an entity it opened, beside the branch's own changes
as they stood when it asked, and a stale commit leaves the stores as they were
([ADR-0004](docs/adr/0004-commit-protects-query-decisions-by-answer-comparison.md),
[ADR-0038](docs/adr/0038-a-decision-rests-on-the-revisions-of-its-entities.md)). A query is deterministic: one that
reads a clock or a random number answers Stale whenever it is asked again. Two answers are the same where they show
the same values, so an answer that shows none, such as a query's blob, answers Stale once another commit wrote its
entities.

Every commit is all or nothing. Two branches racing over one entity, or deciding on one answer, end as one
`Committed` and one `Stale` ([ADR-0009](docs/adr/0009-the-one-commit-step-is-the-mediums-own.md)).

## Modelling

- **A decision** rests on entities read by id through the branch, which the commit protects.
- **A bounded context** is a scope over the one memory of the application: its use cases save and remove their own
  entities and read every other one, and a decision on another context's entity reads it by id through the branch like
  any other, so the commit protects it. `ContextScopes` in
  [`examples/SocialNetwork`](examples/SocialNetwork/UseCases/ContextScopes.cs) states such a scope
  ([ADR-0045](docs/adr/0045-an-application-keeps-one-memory-and-a-context-is-a-scope.md)).
- **A rule that must hold**, such as seats left or a unique name, gets an entity of its own that every writer reads by
  id and saves: the concert with its booked seats, the claim on the name. Racing writers meet on it, and where many
  race at once the entity is hot (below).
- **A fact that exists once** derives its id from its natural key: a like from the user and the post, a username from
  its text. Saving it twice is one entity, and of two commits racing to add it one is `Stale`.
- **A statistic** is a projection over facts: one entity per event, counted by a query. A counter that every writer
  updates makes all racing writers but one `Stale`.
- **After `Stale`**, run the use case again from a new branch, a bounded number of times, or tell the caller what
  changed. A branch commits once.
- **A blob** stands on its own: entities refer to it by id, and it goes when it is deleted itself. What you search by
  stands in an entity that refers to it.
- **A text** is kept by every backend where it holds no NUL and no half of a surrogate pair; a save or a condition with
  any other throws InvalidOperationException.
- **An application** has one memory, composed once, whose blueprints name all its entities: reading one that they
  leave out throws InvalidOperationException, on every backend. An entity kept in another system gets a store of its
  own in that memory, which commits with the others.

### Hot entities

An entity is hot when many writers decide on it at once. A commit that rests on it while another commit changes it is
`Stale`, so its writers commit one after another on every backend. The model spreads them over many entities, the way
a relational schema does with a row per seat, a unique index and a table of facts:

- **A limited supply** is one entity per unit, its id derived from what it belongs to and its number: a concert of 100
  seats has 100 seat entities. A booking picks a seat number, the wished one or one at random, reads that seat by id
  through the branch and saves its claim on it. A taken seat sends it to another number, and one that meets `Stale`
  runs again from a new branch. Writers meet where they claim the same seat. A list of free seats read through the
  branch is a question that every booking changes, so the seat stays the one thing a booking reads.
- **A unique name** is a claim whose id derives from the name. Writers of the same name meet, and every other name
  commits beside them.
- **A count without a limit**, such as likes or views, is a fact per event, saved without a read. Writers never meet,
  and a query counts the facts, answered by a warp where the count is large.

A rule over the whole supply in one number, such as at most 100 bookings counted together, stays hot: its writers
commit one after another, and a use case runs again from a new branch after `Stale`, a bounded number of times.

## Scopes

A scope states what is visible, writable and deletable, such as the posts of the signed-in user, whose id it carries.

```csharp
public sealed class ConditionedAuthorScope(Guid authorId) : IScope<Post>
{
    public bool Includes(Post entity)  => entity.AuthorId == authorId;
    public bool CanWrite(Post entity)  => entity.AuthorId == authorId;
    public bool CanDelete(Post entity) => entity.AuthorId == authorId;

    public OneOf<Expression<Func<Post, bool>>, None> Condition() =>
        (Expression<Func<Post, bool>>)(post => post.AuthorId == authorId);
}

var scoped = new ScopedMemory(
    memory, new EmptyWarps(), new EmptyScopes().With(new ConditionedAuthorScope(signedInUserId)));
```

Make one `ScopedMemory` per signed-in user over the shared memory, holding every rule. Where an entity answers to two
rules, such as tenant and author, one scope states both.

`Condition` hands the rule to the backend as an expression, or answers `None`. An id outside the scope reads as
`NotFound`. A branch throws `UnauthorizedAccessException` when it stages a save or delete the scope
denies, and a save is held to the entity it replaces as well. `scopes.CanWrite(post)` and `scopes.CanDelete(post)` ask
ahead.

An entity no scope covers is visible to everyone, and a scoped branch refuses every save and removal of it. An entity
that everyone may change states so through `UnrestrictedScope<T>`.

A scope may decide by what the memory holds, such as the teams of a manager. Ask that of a branch and lay the scopes
around the same branch, through `AsBranches`; its commit is `Stale` where the answer changes
(`examples/ResourcePlanning/UseCases/ScopedUseCase.cs`).

## Backends

| Backend | Use for |
|---|---|
| `Apia.Ram` | Tests, prototypes, single-process state |
| `Apia.File` | Small apps, CLIs, dev environments, offline tools |
| `Apia.Postgres` | Production, multi-instance deployments |

Use cases stay the same from one to the next. Ram keeps entities as the instances saved, so make them immutable.

## Testing

A use case under test takes a `RamMemory`. A `DeterminismVerifyingMemory` around it asks every query twice and throws,
naming the query, where the two answers differ; it works around the memory of every backend:

```csharp
var memory = new DeterminismVerifyingMemory(
    new RamMemory(
        new EntityBlueprint<User>(user => user.UserId)));
var branch = memory.Branches().Branch();
await branch.Save(new User(userId, "alice"));
await branch.Commit();
```

A test starts from a situation built of objects, which `Apia.Test.Shared` holds for every test project of the
repository. A `Seed` is one entity, a `Scenario` is seeds and smaller
scenarios, and `Plant` saves the whole in one commit, on every backend:

```csharp
var ada = new User(Guid.NewGuid(), "Ada");
var adaGreets = new Scenario(
    new Seed<User>(ada),
    new Seed<Post>(new Post(Guid.NewGuid(), ada.UserId, "Hello", 0, DateTime.UtcNow)));

await adaGreets.Plant(memory);
```

What belongs to an entity is handed to its seed, so the situation reads as one tree. A class of yours says how it
belongs, and takes from its owner what it needs:

```csharp
public sealed class BelongingPost(string content) : IBelonging<User>
{
    public IPlantable Of(User user) =>
        new Seed<Post>(new Post(Guid.NewGuid(), user.UserId, content, 0, DateTime.UtcNow));
}

await new Seed<User>(ada, new BelongingPost("Hello"), new BelongingPost("Bye")).Plant(memory);
```

A situation that comes up often gets a name by wearing `PlantableEnvelope`:

```csharp
public sealed class GreetingUser(User user) : PlantableEnvelope(new Seed<User>(user, new BelongingPost("Hello")));
```

A seed replaces what is stored under its id, so plant into a durable memory only what may be reset
([ADR-0029](docs/adr/0029-a-scenario-is-planted-beside-the-blueprint.md)).

The library's contract suite, [`MemoryTests`](tests/Apia.Tests/Contract/MemoryTests.cs), runs every
promise above on all three backends. Set `APIA_POSTGRES_CONNECTION` to include Postgres; an unreachable
backend is reported as skipped by name.

## Examples

[`examples/Timelines`](examples/Timelines) is a personal timelines application: people create timelines and
post places, links and texts into them, tag them and find them again by tag. It uses Apia's public surface
alone, composes a memory for RAM, File and Postgres, and
[`examples/Timelines.Tests`](examples/Timelines.Tests) runs every use case against all three.

[`examples/Timelines.Web`](examples/Timelines.Web) puts every use case on one page at `http://127.0.0.1:5080`.
It takes every visitor's name on trust, so it is a demonstration for your own machine.

```bash
dotnet run --project examples/Timelines.Web
```

That keeps the timelines in RAM. Add `-- --files <directory>` or `-- --postgres "<connection string>"` to
keep them.

[`examples/ResourcePlanning`](examples/ResourcePlanning) plans the employees of a department: a manager allocates
the members of their teams to projects for a period, an employee is planned up to their full capacity on every
day, and two managers planning one employee at the same moment end with one plan. A manager sees the whole
department and changes the allocations of their own teams; an employee sees their own allocations.
[`examples/ResourcePlanning.Tests`](examples/ResourcePlanning.Tests) runs every use case on RAM, File and Postgres.

[`examples/SocialNetwork`](examples/SocialNetwork) is a social network in one memory, cut into three bounded contexts,
each a folder with a scope of its own: `Membership`, where members register under usernames that stay unique,
`SocialGraph`, where members follow each other, and `Discussion`, where they post, comment and like. A use case writes
the entities of its own context and reads the others: a follow checks the member in the same commit, and the feed reads
the follows and the posts. [`examples/SocialNetwork.Tests`](examples/SocialNetwork.Tests) runs every use case against RAM, File
and Postgres.

## More

The glossary is [CONTEXT.md](CONTEXT.md), the decisions are in [docs/adr](docs/adr). The projects are
consumed from source. MIT, see [LICENSE](LICENSE).
