# Apia

Write a use case once. Run it in RAM, on files or on Postgres.

Apia is a storage library for .NET 9, built of small objects that you compose. This page builds one small
application, and each step adds one idea.

## 1. Start with a use case

Ada wants to post. That is a use case:

```csharp
public sealed class PostCreation(IMemorizing memorizing) : IUseCase<PostCreation.Wish, OneOf<Post, Stale>>
{
    public sealed record Wish(Guid AuthorId, string Content);

    public async Task<OneOf<Post, Stale>> Run(Wish wish)
    {
        var branch = memorizing.NewBranch();
        var post = new Post(Guid.NewGuid(), wish.AuthorId, wish.Content, 0, DateTime.UtcNow);
        await branch.Save(post);
        return await branch.Commit() is { Value: Stale stale } ? stale : post;
    }
}
```

It takes a branch, saves a post and commits. It names no database, no table and no SQL. `IUseCase` is two lines of
your own, as in [`examples/Timelines`](examples/Timelines/UseCases/IUseCase.cs).

## 2. Give it a memory

A memory is where entities live. It has two sides: `Recall()` reads and `Memorizing()` writes.

```csharp
var memory = new RamMemory(
    new EntityBlueprint<Post>(post => post.PostId)
);

await new PostCreation(memory.Memorizing())
    .Run(
        new PostCreation.Wish(ada, "Hello")
    );
```

The blueprint names the entity and its id. That is the whole setup.

## 3. Test it

The same lines make a test. It runs in milliseconds and needs no database:

```csharp
[Fact]
public async Task Run_SavesThePost()
{
    var memory = new RamMemory(
        new EntityBlueprint<Post>(post => post.PostId)
    );

    await new PostCreation(memory.Memorizing())
        .Run(
            new PostCreation.Wish(Guid.NewGuid(), "Hello")
        );

    Assert.Single(
        await memory.Entities<Post>()
            .All()
            .ToListAsync()
    );
}
```

## 4. Ship it on another backend

The use case stays as it is. Only the composition changes:

```csharp
public sealed class ShopBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<User>(user => user.UserId),
    new EntityBlueprint<Post>(post => post.PostId)
);

var prototype = new RamMemory(new ShopBlueprint());
var onDisk = new FileMemory("/var/lib/myapp", new ShopBlueprint());
var inPostgres = new PostgresMemory("Host=db;Database=app;Username=app;Password=…", new ShopBlueprint());
```

| Backend | Use for |
|---|---|
| `RamMemory` | Tests, prototypes, single-process state |
| `FileMemory` | Small apps, CLIs, dev environments, offline tools |
| `PostgresMemory` | Production, multi-instance deployments |

Every backend behaves the same ([ADR-0005](docs/adr/0005-every-backend-behaves-the-same.md)). So the test of step 3
holds for Postgres too.

## 5. Read what was posted

Now Ada wants to see her posts. A reading use case takes the recall:

```csharp
public sealed class PostsByAuthor(IRecall recall) : IUseCase<Guid, IReadOnlyList<Post>>
{
    public async Task<IReadOnlyList<Post>> Run(Guid authorId) =>
        await recall.Entities<Post>()
            .Matching(post => post.AuthorId == authorId)
            .ToListAsync();
}
```

`Matching` reads the entities that meet a condition. `Entity` reads one by id, and `All` reads every one
([ADR-0016](docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md)).

## 6. Ask a bigger question with a query

A feed needs posts, authors and comment counts together. Such a question becomes a class of its own, a query. An
**aggregate** gives many results:

```csharp
public sealed class UserFeedQuery(Guid userId, int limit) : AggregateQueryEnvelope<UserPostSummary>(
    recall => ...
);

await foreach (var summary in
    memory.Recall()
        .Aggregate(
            new UserFeedQuery(userId, 20)
        )
)
    Console.WriteLine(summary.Content);
```

A **projection** gives one result:

```csharp
public sealed class PostCountQuery(Guid authorId) : ProjectionQueryEnvelope<int>(
    async recall =>
        await recall.Entities<Post>()
            .All()
            .CountAsync(post => post.AuthorId == authorId)
);

var count = await memory.Recall()
    .Projection(
        new PostCountQuery(authorId)
    );
```

A query is plain C# over the recall. So it runs on every backend, and the test of step 3 can ask it.

## 7. Make the query fast with a warp

The feed grows, and on Postgres it deserves one SQL statement. A warp is that shortcut: it answers a query faster
than the query answers itself.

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
    documents =>
        new EmptyWarps()
            .With(
                new PostgresUserFeedWarp(documents)
            ),
    new ShopBlueprint()
);
```

The use case asks the same query as before. In tests, `AnswerVerifyingWarps` checks that warp and query agree.
Details: [ADR-0046](docs/adr/0046-a-warp-is-made-for-the-terms-of-its-query.md),
[ADR-0049](docs/adr/0049-a-warp-narrows-by-the-scopes-it-is-handed.md).

## 8. Keep Ada to her own posts with a scope

Ada sees and changes her own posts, and nobody else's. A scope says so, and a `ScopedMemory` wraps the memory you have:

```csharp
public sealed class ConditionedAuthorScope(Guid authorId) : IScope<Post>
{
    public bool Includes(Post entity) => entity.AuthorId == authorId;

    public bool CanWrite(Post entity) => entity.AuthorId == authorId;

    public bool CanDelete(Post entity) => entity.AuthorId == authorId;

    public OneOf<Expression<Func<Post, bool>>, None> Condition() =>
        (Expression<Func<Post, bool>>)(post => post.AuthorId == authorId);
}

var scoped = new ScopedMemory(
    memory,
    new EmptyWarps(),
    new EmptyScopes()
        .With(
            new ConditionedAuthorScope(signedInUserId)
        )
);
```

`new PostCreation(scoped.Memorizing())` is the use case of step 1, unchanged. A post outside the scope reads as
`NotFound`, and a save outside it throws `UnauthorizedAccessException`. Queries and warps answer within the scope too
([ADR-0036](docs/adr/0036-a-scope-carries-what-it-decides-by.md)).

## 9. Let two people write at once

Step 1 answered `Stale`, and here is why. A commit is `Stale` when something the branch read has changed since. The
stores then stay as they were, and the use case runs again on a new branch. Details:
[ADR-0004](docs/adr/0004-commit-protects-query-decisions-by-answer-comparison.md).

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
var branch = memory.NewBranch();
await branch.Save(post with { LikeCount = post.LikeCount + 1 });

await branch.Commit()
    .Switch(
        committed => Log("saved"),
        stale => Log(
            string.Join(
                ", ",
                stale.Changes.Select(change => $"{change.Entity.Name} {change.Id}")
            )
        )
    );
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
    new EntityBlueprint<Post>(post => post.PostId)
);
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
        follow => new { follow.FollowerId, follow.FollowedId }
    )
);
```

An index makes a read faster. The answer stays the same. Details:
[ADR-0043](docs/adr/0043-an-index-stands-in-the-blueprint-beside-the-id.md).

### Blobs

A blob is an entity with raw data of any size. Its entity is called the details.

```csharp
await branch.Save<IBlob<Poster>>(
    new AsBlob<Poster>(
        poster,
        new GivenContent(picture)
    )
);

var found = await recall.Entities<IBlob<Poster>>()
    .Entity(poster.PosterId);
var nightly = recall.Entities<Poster>()
    .Matching(each => each.Title == "Night");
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
    documents =>
        new EmptyWarps()
            .With(
                new PostgresUserFeedWarp(documents)
            ),
    new EmptyChangeStagingStores<IDocumentSession>()
        .With(session => new AuditStore(session)),
    new ShopBlueprint()
);
```

It also takes a Marten store of your own:

```csharp
var inPostgres = new PostgresMemory(
    documentStore,
    new EmptyWarps(),
    new ProcessGuard(
        new SemaphoreSlim(20, 20)
    ),
    new ShopBlueprint()
);
```

Pool sizes and settings: [ADR-0027](docs/adr/0027-a-postgres-memory-is-composed-from-a-connection-string.md),
[ADR-0017](docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md).

## Testing

Test a use case on a `RamMemory`. `DeterminismVerifyingMemory` fails where a query answers differently the second
time.

```csharp
var memory = new DeterminismVerifyingMemory(
    new RamMemory(
        new EntityBlueprint<User>(user => user.UserId)
    )
);
var branch = memory.NewBranch();
await branch.Save(
    new User(userId, "alice")
);
await branch.Commit();
```

A test starts from entities planted into the memory. A `Seed` is one entity, a `Scenario` is several.

```csharp
var ada = new User(Guid.NewGuid(), "Ada");
var adaGreets = new Scenario(
    new Seed<User>(ada),
    new Seed<Post>(
        new Post(Guid.NewGuid(), ada.UserId, "Hello", 0, DateTime.UtcNow)
    )
);

await adaGreets.Plant(memory);
```

What belongs to an entity goes into its seed:

```csharp
public sealed class BelongingPost(string content) : IBelonging<User>
{
    public IPlantable Of(User user) =>
        new Seed<Post>(
            new Post(Guid.NewGuid(), user.UserId, content, 0, DateTime.UtcNow)
        );
}

await new Seed<User>(
    ada,
    new BelongingPost("Hello"),
    new BelongingPost("Bye")
).Plant(memory);
```

A situation that comes up often gets a name:

```csharp
public sealed class GreetingUser(User user) : PlantableEnvelope(
    new Seed<User>(
        user,
        new BelongingPost("Hello")
    )
);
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
