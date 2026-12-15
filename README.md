# Apia

Write a use case once. Run it in RAM, on files or on Postgres.

```csharp
var memory = new RamMemory(new ShopBlueprint());
```

That line is the whole storage setup of a test. Apia is a storage library for .NET 9, built of small objects that you
compose.

## A memory is all a use case knows

A memory has two sides: `Recall()` reads and `Branches()` writes.

```csharp
var memory = new RamMemory(
    new EntityBlueprint<User>(user => user.UserId));

var branch = memory.Branches().Branch();
await branch.Save(new User(userId, "Ada"));
await branch.Commit();

var greeting = await memory.Entity<User>(userId).Match(
    user => $"Hello, {user.Username}",
    _    => "Nobody here by that id");
```

A blueprint names an entity and its id. A branch collects changes, and `Commit` writes them all or none. Your use
case sees `IMemory` and nothing of the database behind it.

## Swap the backend in one line

The use case stays as it is. Only the composition changes:

```csharp
public sealed class ShopBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<User>(user => user.UserId),
    new EntityBlueprint<Post>(post => post.PostId));

var prototype  = new RamMemory(new ShopBlueprint());
var onDisk     = new FileMemory("/var/lib/myapp", new ShopBlueprint());
var inPostgres = new PostgresMemory("Host=db;Database=app;Username=app;Password=…", new ShopBlueprint());
```

| Backend | Use for |
|---|---|
| `RamMemory` | Tests, prototypes, single-process state |
| `FileMemory` | Small apps, CLIs, dev environments, offline tools |
| `PostgresMemory` | Production, multi-instance deployments |

Every backend behaves the same ([ADR-0005](docs/adr/0005-every-backend-behaves-the-same.md)). So you test in RAM in
milliseconds and ship on Postgres.

## Read entities in one call

```csharp
var ada      = await memory.Entity<User>(userId);
var everyone = memory.All<User>();
var adas     = memory.Matching<User>(user => user.Username == "Ada");
```

`Entity` reads one by id. `All` reads every one. `Matching` reads the ones that meet a condition
([ADR-0016](docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md)).

## A query is an object

A question to the memory is a class of its own. It has a name, and it carries its implementation. There are two
kinds.

An **aggregate** gives many results:

```csharp
public sealed class UserFeedQuery(Guid userId, int limit) : AggregateQueryEnvelope<UserPostSummary>(
    recall => ...
);

await foreach (var summary in memory.Aggregate(new UserFeedQuery(userId, 20)))
    Console.WriteLine(summary.Content);
```

A **projection** gives one result:

```csharp
public sealed class PostCountQuery(Guid authorId) : ProjectionQueryEnvelope<int>(
    async recall =>
        await recall.All<Post>()
            .CountAsync(post => post.AuthorId == authorId)
);

var count = await memory.Projection(new PostCountQuery(authorId));
```

A query is plain C# over the recall. So it runs on every backend, and a test asks it of a `RamMemory`.

## A warp makes a query fast

Some questions deserve one SQL statement. A warp is that shortcut: it answers a query faster than the query answers
itself.

The query stays as it is and gives its values to the warp as `Terms`:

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
    (terms, recall, scopes) => ... // narrows users, posts and comments by new IsInScope<User>(scopes) and the others
);

var memory = new PostgresMemory(
    connection,
    "shop",
    documents => new EmptyWarps().With(new PostgresUserFeedWarp(documents)),
    new ShopBlueprint());
```

The use case asks the same query as before. In tests, `AnswerVerifyingWarps` checks that warp and query agree.
Details: [ADR-0046](docs/adr/0046-a-warp-is-made-for-the-terms-of-its-query.md),
[ADR-0049](docs/adr/0049-a-warp-narrows-by-the-scopes-it-is-handed.md).

## A scope wraps a memory

Who may see what? A scope answers that, and a `ScopedMemory` wraps the memory you have:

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

The use case takes the scoped memory and needs no check of its own. An entity outside the scope reads as `NotFound`,
and a save outside it throws `UnauthorizedAccessException`. Queries and warps answer within the scope too
([ADR-0036](docs/adr/0036-a-scope-carries-what-it-decides-by.md)).

---

## Branches and stale commits

A branch is a unit of work.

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

A commit is `Stale` when something the branch read has changed since. The stores then stay as they were. Of two
branches racing over one entity, one is `Committed` and one is `Stale`. Details:
[ADR-0004](docs/adr/0004-commit-protects-query-decisions-by-answer-comparison.md),
[ADR-0038](docs/adr/0038-a-decision-rests-on-the-revisions-of-its-entities.md).

## Modelling

| You have | Model it as |
|---|---|
| A decision | Read its entities by id through the branch. The commit protects them. |
| A bounded context | A scope over the one memory ([ADR-0045](docs/adr/0045-an-application-keeps-one-memory-and-a-context-is-a-scope.md)). |
| A rule that must hold | An entity of its own, which every writer reads by id and saves. |
| A fact that exists once | An entity whose id is derived from its natural key. |
| A statistic | A query that counts facts. |
| A `Stale` commit | Run the use case again on a new branch. |
| An application | One memory, composed once, with a blueprint for every entity. |

### Hot entities

An entity is hot when many writers decide on it at once. All but one are `Stale`. Spread the writers over many
entities:

| You have | Model it as |
|---|---|
| A limited supply | One entity per unit: 100 seats are 100 entities. |
| A unique name | A claim whose id is derived from the name. |
| A count without a limit | One fact per event, and a query that counts them. |

## Blueprints

A class joins the blueprints of an application into one:

```csharp
public sealed class ShopBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<User>(user => user.UserId),
    new EntityBlueprint<Post>(post => post.PostId));
```

Details: [ADR-0033](docs/adr/0033-a-memory-is-composed-of-blueprints.md),
[ADR-0031](docs/adr/0031-an-identity-reaches-a-backend-as-an-expression.md).


### Indexes

Index every member a condition narrows by.

```csharp
new EntityBlueprint<Follow>(
    follow => follow.FollowId,
    new EntityIndexes<Follow>(
        follow => follow.FollowedId,
        follow => new { follow.FollowerId, follow.FollowedId }));
```

An index makes a read faster. The answer stays the same. Details:
[ADR-0043](docs/adr/0043-an-index-stands-in-the-blueprint-beside-the-id.md).

### Blobs

A blob is an entity with raw data of any size. Its entity is called the details.

```csharp
await branch.Save<IBlob<Poster>>(new AsBlob<Poster>(poster, new GivenContent(picture)));

var found = await recall.Entity<IBlob<Poster>>(poster.PosterId);
var nightly = recall.Matching<Poster>(each => each.Title == "Night");
```

The details are read and searched like every other entity. The `BlobFeature` names where the raw data lies. Details:
[ADR-0048](docs/adr/0048-a-blobs-details-are-an-entity.md).

## Postgres

`new PostgresMemory(connection, blueprints)` creates its tables and indexes. Make one per process.

It takes warps and stores of your own as well:

```csharp
var inPostgres = new PostgresMemory(
    connection,
    "shop",
    documents => new EmptyWarps().With(new PostgresUserFeedWarp(documents)),
    new EmptyChangeStagingStores<IDocumentSession>().With(session => new AuditStore(session)),
    new ShopBlueprint());
```

It also takes a Marten store of your own:

```csharp
var inPostgres = new PostgresMemory(
    documentStore,
    new EmptyWarps(),
    new ProcessGuard(new SemaphoreSlim(20, 20)),
    new ShopBlueprint());
```

Pool sizes and settings: [ADR-0027](docs/adr/0027-a-postgres-memory-is-composed-from-a-connection-string.md),
[ADR-0017](docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md).

## Testing

Test a use case on a `RamMemory`. `DeterminismVerifyingMemory` fails where a query answers differently the second
time.

```csharp
var memory = new DeterminismVerifyingMemory(
    new RamMemory(
        new EntityBlueprint<User>(user => user.UserId)));
var branch = memory.Branches().Branch();
await branch.Save(new User(userId, "alice"));
await branch.Commit();
```

A test starts from entities planted into the memory. A `Seed` is one entity, a `Scenario` is several.

```csharp
var ada = new User(Guid.NewGuid(), "Ada");
var adaGreets = new Scenario(
    new Seed<User>(ada),
    new Seed<Post>(new Post(Guid.NewGuid(), ada.UserId, "Hello", 0, DateTime.UtcNow)));

await adaGreets.Plant(memory);
```

What belongs to an entity goes into its seed:

```csharp
public sealed class BelongingPost(string content) : IBelonging<User>
{
    public IPlantable Of(User user) =>
        new Seed<Post>(new Post(Guid.NewGuid(), user.UserId, content, 0, DateTime.UtcNow));
}

await new Seed<User>(ada, new BelongingPost("Hello"), new BelongingPost("Bye")).Plant(memory);
```

A situation that comes up often gets a name:

```csharp
public sealed class GreetingUser(User user) : PlantableEnvelope(new Seed<User>(user, new BelongingPost("Hello")));
```

A seed replaces what is stored under its id. Details:
[ADR-0029](docs/adr/0029-a-scenario-is-planted-beside-the-blueprint.md).

## Examples

| Example | Shows |
|---|---|
| [`examples/Timelines`](examples/Timelines) | Timelines with posts and tags, and a web page over every use case. |
| [`examples/ResourcePlanning`](examples/ResourcePlanning) | Managers plan employees, with scopes that read the memory. |
| [`examples/SocialNetwork`](examples/SocialNetwork) | Three bounded contexts in one memory. |

Each has a test project that runs every use case on RAM, File and Postgres.

```bash
dotnet run --project examples/Timelines.Web
```

The page is at `http://127.0.0.1:5080` and keeps its data in RAM. It trusts every name, so run it on your own machine.

## More

The glossary is [CONTEXT.md](CONTEXT.md), the decisions are in [docs/adr](docs/adr). The projects are
consumed from source. MIT, see [LICENSE](LICENSE).
