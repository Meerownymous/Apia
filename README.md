# Apia

Write a use case once. Run it in RAM, on files or on Postgres.

Apia is a storage library for .NET 10, built of small objects that you compose.

## Why Apia?

Because we do not want to bind your business logic closely to a specific storage technology. By strictly applying Clean
Architecture patterns, Apia allows us to build your complete business logic without choosing a storage technology
upfront.

In normal development processes, it is common to choose between SQL, document store or others upfront, and then build the
use cases. Apia introduces the idea of a single storage object through which every read and write is channeled: the
**External Memory Pattern**.

### Start simple, and swap in the storage later

When starting our design process, we just use a file-based memory. We even use RAM if we want to develop the business
logic before thinking about persistence. Then, when our app grows and moves towards release, we can effortlessly swap in SQL or another appropriate storage technology.

### The use case stays clean

![Storage technology settles in a storage-specific use case; with Apia, data alone passes the memory](docs/images/comparison.svg)

In common storage design patterns, details of one storage pollute our use case. 
Take this example: an author should pin three posts at most, also when several people click at once.

![One rule, written for EF Core and again for files; with Apia, one use case serves both](docs/images/code.svg)

We do not want to write a use case again if we change the storage. With Apia, we write it once, and run it in RAM, on files and
on Postgres.

## A memory

We keep our entities in a memory. We read them on one side, and change them on the other:

```csharp
public interface IMemory
{
    // For reading alone.
    IRecall Recall();

    // For changing, and for reading on the way.
    IMemorizing Memorizing();

    // The same memory, for what the scopes let through.
    IMemory Scoped(IScopes scopes);
}
```

## Read with a use case

> **Ada:** As a user, I want to see my posts.\
> **Dev:** As a developer, I want to read them, wherever they are stored.

A use case is one thing a user wants done. Here Ada wants to read posts, so we give the use case an `IRecall`.
What she asks for is the `Wish`:

```csharp
public sealed class PostsByAuthor(IRecall recall)
    : IUseCase<PostsByAuthor.Wish, IReadOnlyList<Post>>
{
    // What Ada asks for: the posts of one author.
    public sealed record Wish(Guid AuthorId);

    // We read the posts that she wrote.
    public async Task<IReadOnlyList<Post>> Run(Wish wish) =>
        await recall.Entities<Post>()
            .Matching(post => post.AuthorId == wish.AuthorId)
            .ToListAsync();
}
```

With a recall we read entities: with `Matching` those that meet a condition, with `Entity` one by id, and with `All` every
one. We write no table name and no SQL.

`IUseCase` is two lines that we write ourselves, as in [`examples/Timelines`](examples/Timelines/UseCases/IUseCase.cs).

## Give it a memory

We start with a `RamMemory`, which keeps our entities in RAM. We give its `Recall()` to the use case:

```csharp
// We set up a memory in RAM.
var memory = new RamMemory(
    // A post is an entity, and PostId is its id.
    new EntityBlueprint<Post>(post => post.PostId)
);

// We run the use case and get Ada's posts.
var posts = await new PostsByAuthor(memory.Recall())
    .Run(new(ada));
```

With the blueprint we name the entity and its id. That is all we set up.

## Write with a use case

> **Ada:** As a user, I want to post.\
> **Dev:** As a developer, I want the post stored, whole or never.

Here Ada wants to change something, so we give the use case an `IMemorizing`. With `CommitOrThrow` we get a branch. We
save to it, and Apia writes all our changes at once when the block ends:

```csharp
public sealed class PostCreation(IMemorizing memorizing)
    : IUseCase<PostCreation.Wish, Post>
{
    // What Ada asks for: her text, posted under her name.
    public sealed record Wish(Guid AuthorId, string Content);

    // We save a new post, and commit when the block ends.
    public Task<Post> Run(Wish wish) =>
        memorizing.CommitOrThrow(async branch =>
        {
            var post = new Post(
                Guid.NewGuid(),
                wish.AuthorId,
                wish.Content,
                0,
                DateTime.UtcNow
            );
            await branch.Save(post);
            return post;
        });
}
```

We do not want half a change to be stored if something fails on the way. So if our block throws, Apia writes nothing.

## Test both

Now we test both use cases together. We test in RAM, so it is fast and needs no database:

```csharp
[Fact]
public async Task Run_GivesThePostsOfTheAuthor()
{
    var ada = Guid.NewGuid();
    // We set up a memory in RAM.
    var memory = new RamMemory(
        new EntityBlueprint<Post>(post => post.PostId)
    );

    // Ada creates a post.
    await new PostCreation(memory.Memorizing())
        .Run(new(ada, "Hello"));

    // We find this one post when we read hers.
    Assert.Single(
        await new PostsByAuthor(memory.Recall())
            .Run(new(ada))
    );
}
```

## Switch from RAM to files to Postgres

With a backend we choose where the memory keeps our entities: in RAM, in files or in a database. We swap it in one line,
and leave our use cases as they are:

![The storage is swapped: storage-specific use cases are rewritten, use cases with Apia stay](docs/images/swap.svg)

We do not want to repair our use cases if we move to another storage. With Apia, we swap the storage and are done.

### One use case, three storages

![The same use case and the same memory above RAM, files and Postgres](docs/images/backends.svg)

We do not want to deal with the technology of each storage in our use case. The memory does it for us, and we get the
same entities from all three. We only change the line that builds the memory:

```csharp
// We define the structure: our entities and their ids.
public sealed class ShopBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<User>(user => user.UserId),
    new EntityBlueprint<Post>(post => post.PostId)
);

// We set up a memory in RAM.
var prototype = new RamMemory(
    new ShopBlueprint()
);

// We set up a memory in files, in this folder.
var onDisk = new FileMemory(
    "/var/lib/myapp",
    new ShopBlueprint()
);

// We set up a memory in Postgres, in this database.
var inPostgres = new PostgresMemory(
    "Host=db;Database=app;Username=app;Password=…",
    new ShopBlueprint()
);
```

| Backend | Use for |
|---|---|
| `RamMemory` | Tests, prototypes, single-process state |
| `FileMemory` | Small apps, CLIs, dev environments, offline tools |
| `PostgresMemory` | Production, multi-instance deployments |

We do not want our app to act differently if we change the backend
([ADR-0005](docs/adr/0005-every-backend-behaves-the-same.md)). So we can trust the test above on Postgres too.

## Ask a bigger question with a query

> **Ada:** As a user, I want a feed of posts with their authors.\
> **Dev:** As a developer, I want to ask for it in one place.

For a feed, Ada needs posts, authors and comment counts together. We write such a question as a class, a query. If
we want to ask for a bunch of entities, we create an **aggregate**:

```csharp
// We define the query: what we ask with, and what we get.
public sealed class UserFeedQuery(Guid userId, int limit)
    : AggregateQueryEnvelope<UserPostSummary>(
        recall => ...
    );

// We ask it, and get one summary after the other.
await foreach (var summary in
    memory.Aggregate(
        new UserFeedQuery(userId, 20)
    )
)
    Console.WriteLine(summary.Content);
```

If we want to ask for one result, such as a sum, we create a **projection**:

```csharp
// We define the query: how much an author wrote.
public sealed class LetterCountQuery(Guid authorId)
    : ProjectionQueryEnvelope<int>(
        async recall =>
            await recall.Entities<Post>()
                .Matching(post => post.AuthorId == authorId)
                .Select(post => post.Content.Length)
                .SumAsync()
    );
```

A count is there already. On Postgres the database counts, and we write no SQL:

```csharp
// We ask it, and get one number.
var count = await memory.Recall()
    .Projection(
        new CountQuery<Post>(post => post.AuthorId == authorId)
    );
```

A count in a branch includes what we saved there, so it loads the posts it counts. Details:
[ADR-0082](docs/adr/0082-a-count-needs-no-warp-of-its-own.md).

We write a query in plain C#. So we can run it on every backend, and test it in RAM.

## Make the query fast with a warp

> **Ada:** As a user, I want my feed at once.\
> **Dev:** As a developer, I want one SQL statement on Postgres, and my query kept.

We do not want Ada to wait if there are many posts to read. With a warp, we answer the query by one fast statement.

![A count of 50,000 posts on Postgres: 49 ms by the query itself, 1.3 ms through a warp](docs/images/warp.svg)

On the left we fetch every post to count it, on the right we fetch the finished count. The rings show both times in slow
motion, measured in [Does this cost me performance?](#does-this-cost-me-performance).

We keep what the query does, and hand its values to the warp as `Terms`:

```csharp
// The query hands its values to a warp, if there is one.
public sealed class UserFeedQuery(Guid userId, int limit)
    : AggregateQueryEnvelope<UserPostSummary>(
        new TermedAggregateQuery<UserFeedQuery.Terms, UserPostSummary>(
            new Terms(userId, limit),
            Feed
        )
    )
{
    // The values the query asks with, handed to its warp.
    public sealed record Terms(Guid UserId, int Limit);

    // Without a warp, the query reads the feed in plain C#.
    private static IAsyncEnumerable<UserPostSummary> Feed(
        Terms terms,
        IRecall recall
    ) => ...;
}

// The warp answers the same query by one SQL statement.
public sealed class PostgresUserFeedWarp(IDocumentStore store)
    : AggregateWarpEnvelope<UserFeedQuery.Terms, UserPostSummary>(
        // Narrows what it reads by new IsInScope<User>(scopes).
        (terms, recall, scopes) => ...
    );

// We set up the memory in Postgres, and add the warp.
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

A projection takes its `Terms` by `TermedProjectionQuery`, and its warp wears `ProjectionWarpEnvelope`.

We change nothing in the use case. In tests, `AnswerVerifyingWarps` tells us if warp and query disagree.
Details: [ADR-0046](docs/adr/0046-a-warp-is-made-for-the-terms-of-its-query.md),
[ADR-0049](docs/adr/0049-a-warp-narrows-by-the-scopes-it-is-handed.md).

### Swapping the storage never breaks your use cases

![The storage of an optimized use case is swapped: three steps for a storage-specific use case, two with Apia](docs/images/swap-optimized.svg)

We do not want Ada to lose her feed if we swap the storage. It works at once, and we make it fast again with a new warp.

## Restrict the memory with a scope

> **Ada:** As a user, I want my posts to be mine alone.\
> **Dev:** As a developer, I want to say so once, for every use case.

If we want to limit which posts someone may read, write and delete, we create a scope:

```csharp
// We define the scope: authors reach their own posts alone.
public sealed class AuthorScopes(Guid authorId) : ScopesEnvelope(
    new EntityScopes<Post>(post => post.AuthorId == authorId)
);
```

If we want other rules for saving than for reading, we hand over a function for each.

With `Scoped` we put the scopes around the memory we have:

```csharp
// We put Ada's scope around the memory.
var scoped = memory.Scoped(
    new AuthorScopes(ada)
);
```

We get a memory again. So we give it to the same use cases, in the same place:

```csharp
// Ada reads her own posts.
var own = await new PostsByAuthor(scoped.Recall())
    .Run(new(ada));

// Bob's posts are outside the scope: this gives none.
var foreign = await new PostsByAuthor(scoped.Recall())
    .Run(new(bob));

// A post under Bob's name throws UnauthorizedAccessException.
await new PostCreation(scoped.Memorizing())
    .Run(new(bob, "Hello"));
```

### Several entities, several roles

![One use case over one memory: a user reads own posts, a supervisor those of the team, an admin every post](docs/images/scope.svg)

We write one use case for a user, a supervisor and an admin. Our scope lets through the posts a person may read, and the
others burst at it.

We write the scopes of each entity, and list the ones that belong together in a bundle:

```csharp
// A user reaches their own posts and comments.
public sealed class UserScopes(Guid userId) : ScopesEnvelope(
    new AuthorScopes(userId),
    new CommenterScopes(userId)
);
```

We write three bundles: for an admin, a supervisor and a user. In one class we pick the bundle of the person signed in:

```csharp
// We pick the scopes by the role of the person signed in.
public sealed class SignedInMemory(IMemory memory, User user)
    : MemoryEnvelope(() =>
        memory.Scoped(
            user.Role switch
            {
                Role.Admin => new AdminScopes(),
                Role.Supervisor => new SupervisorScopes(user.TeamId),
                _ => new UserScopes(user.UserId)
            }
        )
    );
```

We give this memory to every use case, where a request comes in:

```csharp
// We read posts: the use case gets a recall.
app.MapGet("/posts", async (User user) =>
    await new PostsByAuthor(
        new SignedInMemory(memory, user)
            .Recall()
    ).Run(new(user.UserId))
);

// We create a post: the use case gets the side for changes.
app.MapPost("/posts", async (User user, string text) =>
    await new PostCreation(
        new SignedInMemory(memory, user)
            .Memorizing()
    ).Run(new(user.UserId, text))
);
```

We do not want to think of roles if we write a use case. `PostsByAuthor` is the same for all three, and an admin
sees more than a user. For a new role, we add one line to the `switch`.

### Warps within a scope

We do not want Bob to see Ada's posts if a warp answers his query. So Apia gives each warp the scopes, and the warp
narrows by them.

In SQL, we read from the rows that the scope lets through. Where no scope covers an entity, these are all of its rows:

```csharp
// The warp reads the feed of a member in one statement.
public sealed class PostgresFeedWarp(IDocumentStore store)
    : AggregateWarpEnvelope<FeedQuery.Terms, Post>(
        (terms, _, scopes) =>
            new PostgresResults<Post>(
                store,
                // Only the follows and posts the scopes let through.
                new ScopedPostgresRows<Follow>(store, scopes),
                new ScopedPostgresRows<Post>(store, scopes),
                // Apia puts both into the statement as subqueries.
                // An indexed id, text or number has a column there:
                // member_ and its name in snake case.
                (follows, posts) =>
                    $"select p.data from {posts} p "
                    + "where p.member_author_id in ("
                    + $"select f.member_followed_id from {follows} f "
                    + "where f.member_follower_id = @member)",
                new NpgsqlParameter("member", terms.MemberId)
            )
                .OrderByDescending(post => post.PostedAt)
                .ThenBy(post => post.PostId)
    );
```

A warp in C# narrows by `new IsInScope<Follow>(scopes)`, and `PostgresNumber` reads one number. Details:
[ADR-0081](docs/adr/0081-a-scope-says-how-far-it-narrows.md).

We name the warps once, where we build the memory. With `Scoped` we take them along
([ADR-0051](docs/adr/0051-a-memory-scopes-itself-and-takes-its-warps-along.md),
[ADR-0049](docs/adr/0049-a-warp-narrows-by-the-scopes-it-is-handed.md)).

## Let two people write at once

> **Ada and Bob:** As users, we want to like the same post at the same moment.\
> **Dev:** As a developer, I want neither like lost.

We do not want to lose Ada's change if Bob saves at the same moment. If he was faster, Apia writes nothing for Ada, and
her commit is `Stale`. We then run the use case again, and we choose how to hear of it:

| We write | Where the commit is `Stale` |
|---|---|
| `await memory.CommitOrThrow(async branch => …)` | It throws `DBConcurrencyException`, which names what changed. |
| `await memory.Commit(async branch => …)` | It answers `Stale` as a value, and APIA7002 warns where nothing reads it. |

If we open a branch ourselves, we call `branch.CommitOrThrow()` or `branch.Commit()`. Details:
[ADR-0004](docs/adr/0004-commit-protects-query-decisions-by-answer-comparison.md).

## Does this cost me performance?

> **Ada, and many like her:** As users, we want our posts at once.\
> **Dev:** As a developer, I want to know what I pay for the free choice of storage.

**First, what we get:**

| We want to | With Apia |
|---|---|
| Start a new application | We set up almost nothing, and focus on our business logic. |
| Test our use cases | We run them in RAM, so it is easy and fast. |
| Scale when we need to | We switch the storage, and keep our use cases. |
| Speed up a slow query | We write a warp, and change nothing else. |

**Then, what we pay:** little to nothing. On Postgres, Apia reads a post faster than EF Core and counts all posts as
fast. Saves, changes and the count of one author's posts reach 84 to 99 percent of its speed.

### Next to EF Core and Dapper

![Reads, saves, changes and counts in one second with Apia, EF Core and Dapper, among 5 million posts](docs/images/versus.svg)

We ran the same five tasks on the same Postgres, eight requests at a time, without a pause. Of two changes at once, each
way lets one win, so no change is lost. Apia answers the counts through warps.

### One Postgres goes a long way

![One Postgres is under 1% busy with a small social network, 2% with a medium and 11% with a large one](docs/images/apps.svg)

By our measurements, one Postgres on a laptop carries the busiest time of a social network with 250,000 people a day.
A team tool needs under one percent of it.

### Our data grows, and our app stays fast

![Postgres at 50,000, 1 million and 5 million posts: reads, commits and counts](docs/images/growth.svg)

With a hundred times the posts, Postgres still saves two thirds as many a second. A count of them all takes 6.4 s by
then, and 73 ms through a warp. So we write a warp if our users ask often.

### Start small, and switch when we need to

![Reads and commits in one second, with RAM, files and Postgres side by side](docs/images/load.svg)

We test in RAM, where 10,000 saves take about 0.14 s. We start with files, and move to Postgres when many people write.
A file commit costs one flush to disk, so files save the slowest.

### All the numbers

| A second, 50 000 posts | Apia | EF Core | Dapper |
|---|---|---|---|
| Read a post by id | 19 500 | 16 400 | 17 200 |
| Save a new post | 9 370 | 9 550 | 9 980 |
| Read a post, change it, save it | 5 630 | 5 960 | 6 210 |
| Count all posts | 1 410 | 1 390 | 1 400 |
| Count the posts of one author | 14 000 | 16 400 | 17 200 |

| A second, 5 million posts | Apia | EF Core | Dapper |
|---|---|---|---|
| Read a post by id | 13 500 | 10 200 | 12 400 |
| Save a new post | 6 420 | 7 570 | 8 830 |
| Read a post, change it, save it | 3 200 | 3 800 | 3 980 |
| Count all posts | 16 | 16 | 16 |
| Count the posts of one author | 8 060 | 8 130 | 8 270 |

| A second, 50 000 posts | RAM | File | Postgres |
|---|---|---|---|
| Read a post by id | 401 000 | 22 800 | 19 500 |
| Save a new post | 74 000 | 230 | 9 370 |
| Read a post, change it, save it | 49 100 | 204 | 5 630 |

| One count of all posts on Postgres | 50 000 posts | 1 million | 5 million |
|---|---|---|---|
| The query by itself | 49 ms | 1 s | 6.4 s |
| Through its warp | 1.3 ms | 14 ms | 73 ms |

We measured on one laptop: Release, Postgres 16 in Docker on macOS. RAM, files and the single counts come from an
earlier run. The decisions behind the numbers:
[ADR-0017](docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md),
[ADR-0023](docs/adr/0023-a-file-commit-is-one-frame-of-the-directorys-log.md),
[ADR-0038](docs/adr/0038-a-decision-rests-on-the-revisions-of-its-entities.md),
[ADR-0069](docs/adr/0069-postgres-commits-that-wait-together-write-as-one.md).

We can [measure it again](measurements/Comparison), in a database that the program makes and drops:

```bash
cd measurements/Comparison
POSTGRES="Host=localhost;Database=apia;Username=apia;Password=apia"
dotnet run -c Release -- "$POSTGRES" 50000
```

### One memory writes to one primary

With each commit we write one transaction on one database primary. If we need more writes than it carries, across regions
or shards, one memory is too small ([ADR-0008](docs/adr/0008-four-seams-one-transaction.md)).

---

## Branches and stale commits

We collect our changes in a branch, and commit them as one.

```csharp
public interface IBranch
{
    // We read what is stored, with our changes over it.
    IRecall Recall();

    // We collect changes. Nothing is written yet.
    Task Save<T>(T entity);
    Task Delete<T>(Guid id);

    // We ask for the id of an entity.
    Guid Id<T>(T entity);

    // We write all changes at once, or learn that we are stale.
    Task<OneOf<Committed, Stale>> Commit();
}
```

```csharp
// We open a branch and read the post through it.
var branch = memory.NewBranch();
var found = await branch.Entities<Post>()
    .Entity(postId);

// We change the post we read, and leave a missing one alone.
await found.Match(
    post => branch.Save(post with { Content = "Hello again" }),
    _ => Task.CompletedTask
);

// We commit, and answer both outcomes.
await branch.Commit()
    .Switch(
        committed => Log("saved"),
        // We name each entity that somebody else changed.
        stale => Log(
            string.Join(
                ", ",
                stale.Changes.Select(change =>
                    $"{change.Entity.Name} {change.Id}"
                )
            )
        )
    );
```

We do not want to decide on old data. If somebody changed what our branch has read, our commit is `Stale`, and Apia
writes nothing. Details:
[ADR-0004](docs/adr/0004-commit-protects-query-decisions-by-answer-comparison.md),
[ADR-0038](docs/adr/0038-a-decision-rests-on-the-revisions-of-its-entities.md).

## Modelling

| We have | We model it as |
|---|---|
| A decision | Read its entities by id through the branch. The commit protects them. |
| A bounded context | A scope over the one memory ([ADR-0045](docs/adr/0045-an-application-keeps-one-memory-and-a-context-is-a-scope.md)). |
| A rule that must hold | An entity of its own, which every writer reads by id and saves. |
| A fact that exists once | An entity whose id is derived from its natural key. |
| A statistic | A query that counts facts. |
| A `Stale` commit | Run the use case again on a new branch. |
| An application | One memory, composed once, with a blueprint for every entity. |

### Hot entities

We do not want our users to wait for each other if many of them change the same entity. We call such an entity hot: one
of them wins, and all others are `Stale`. We spread them over many entities:

| We have | We model it as |
|---|---|
| A limited supply | One entity per unit: 100 seats are 100 entities. |
| A unique name | A claim whose id is derived from the name. |
| A count without a limit | One fact per event, and a query that counts them. |

We want to notice a hot entity early. If we write this line, our build warns us with APIA7001:

```csharp
// Everybody who likes the post changes this one entity.
await branch.Save(post with { Likes = post.Likes + 1 });
```

If only one person changes the entity, such as a cart, we suppress the warning and say why. Details:
[ADR-0062](docs/adr/0062-the-package-warns-of-a-hot-entity.md).

We measured it on Postgres: likes a second on one post, against likes as facts of their own:

| Writers | 1 | 8 | 64 |
|---|---|---|---|
| All change the one post | 622 | 316 | 27 |
| Each saves a fact | 419 | 1 843 | 1 880 |

We lost no like either way. On the one post, 98 of 100 commits were `Stale` at 64 writers, and we ran them again. As
facts, no commit was `Stale`, and a warp counts them 1 067 times a second.
[`examples/SocialNetwork`](examples/SocialNetwork) shows it: we count by `CountQuery`
([#66](https://github.com/Meerownymous/Apia/issues/66)), and our stores keep the likes and count nothing
([ADR-0075](docs/adr/0075-a-store-keeps-entities-and-no-rule-of-the-domain.md)).

## Blueprints

If we have many blueprints, we join them in one class:

```csharp
// We define the structure: our entities and their ids.
public sealed class ShopBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<User>(user => user.UserId),
    new EntityBlueprint<Post>(post => post.PostId)
);
```

Details: [ADR-0033](docs/adr/0033-a-memory-is-composed-of-blueprints.md),
[ADR-0031](docs/adr/0031-an-identity-reaches-a-backend-as-an-expression.md).


### Indexes

We index every member that a condition narrows by.

```csharp
new EntityBlueprint<Follow>(
    follow => follow.FollowId,
    new EntityIndexes<Follow>(
        // We search by one member.
        follow => follow.FollowedId,
        // We search by two members together.
        follow => new { follow.FollowerId, follow.FollowedId }
    )
);
```

If we want to read faster, we add an index, and get the same answer. On Postgres an
indexed member gets a column of its own, so a warp counts by the index alone. Details: [ADR-0043](docs/adr/0043-an-index-stands-in-the-blueprint-beside-the-id.md),
[ADR-0064](docs/adr/0064-an-indexed-member-has-a-column-on-postgres.md).

### Blobs

If we want to save raw data of any size, such as a picture, we create a blob. We call the entity that
describes it the details. The blueprint says which entity has blobs, and stays the same on every backend:

```csharp
// A poster has a picture beside it.
new EntityBlueprint<Poster>(poster => poster.PosterId)
    .WithBlobs()
```

We save and read the picture together with its details:

```csharp
// We save a picture together with its details.
await branch.Save<IBlob<Poster>>(
    new AsBlob<Poster>(
        poster,
        new GivenContent(picture)
    )
);

// We read the blob: the details and the picture.
var found = await recall.Entities<IBlob<Poster>>()
    .Entity(poster.PosterId);

// We search the details alone.
var nightly = recall.Entities<Poster>()
    .Matching(each => each.Title == "Night");
```

We read and search the details like every other entity. Each memory brings a place for the raw data, its contents:

| Memory | Where the raw data lies |
|---|---|
| `RamMemory` | In the process |
| `FileMemory` | In the folder `contents` of its directory |
| `PostgresMemory` | In a table of its schema |

If we want the raw data elsewhere, we name the contents ourselves. On Postgres we do so if many people stream
large files at once, for each stream holds a connection of the memory:

```csharp
new EntityBlueprint<Poster>(poster => poster.PosterId)
    .WithBlobs(
        // Ten connections at most, in a pool of their own.
        new PostgresContents(connection, "shop", poolSize: 10)
    )
```

Details: [ADR-0048](docs/adr/0048-a-blobs-details-are-an-entity.md),
[ADR-0083](docs/adr/0083-a-memory-brings-the-contents-of-its-blobs.md).

### A seldom written entity is read once

If we read all posts all day and write them now and then, we mark them as seldom written. The memory then
answers a read of all posts again, until a commit writes a post.

```csharp
// We let the memory answer all posts again, until a commit writes one.
new EntityBlueprint<Post>(post => post.PostId)
    .SeldomWritten()
```

A read of all 1,000 posts takes 0.55 ms on Postgres, where it took 2.6 ms. The memory only asks how many commits wrote
posts. The store of posts counts the commits that write into it, so every other commit costs nothing more.

We do not want a memory to answer old posts if another memory over our storage wrote new ones. So every memory over
that storage marks posts as seldom written:

```csharp
// A memory without it would write posts uncounted.
var posts = new EntityBlueprint<Post>(post => post.PostId)
    .SeldomWritten();
var reading = new PostgresMemory(connection, posts);
var writing = new PostgresMemory(connection, posts);
```

Details: [ADR-0071](docs/adr/0071-a-commit-counts-the-commits-of-each-entity.md),
[ADR-0072](docs/adr/0072-a-store-remembers-its-answers-while-the-commit-count-stands.md).

### A condition the storage cannot translate

If we want the posts longer than 100 characters, we ask for
`post.Content.Length > 100`. No storage translates that alike, so the read stops with a message that names it. We
let posts allow unwarped filtering, and the memory tests that part in our process:

```csharp
// We let our process test what the storage cannot.
new EntityBlueprint<Post>(post => post.PostId)
    .AllowingUnwarpedFiltering()

// The storage narrows by the author, our process by the length.
recall.Entities<Post>()
    .Matching(post =>
        post.AuthorId == authorId && post.Content.Length > 100
    )
```

The storage still narrows by every part joined with `&&` that it translates. A condition without such a part reads
all posts: of 50,000 on Postgres, that takes 45 ms, where the posts of one author take 13 ms. If a read grows
too slow, we give its query a warp.

Details: [ADR-0074](docs/adr/0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md),
[ADR-0016](docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md).

## Postgres

`new PostgresMemory(connection, blueprints)` creates its tables and indexes. We make one per process.

We can hand it our own warps and stores:

```csharp
var inPostgres = new PostgresMemory(
    connection,
    // The schema in the database.
    "shop",
    // The warps that answer our queries.
    documents =>
        new EmptyWarps()
            .With(
                new PostgresUserFeedWarp(documents)
            ),
    // A store of our own, for one entity.
    new EmptyChangeStagingStores<IDocumentSession>()
        .With(session => new AuditStore(session)),
    // The structure: our entities and their ids.
    new ShopBlueprint()
);
```

A table has the name of its entity and eight digits that stand for the name with its namespace. A warp
in SQL asks the Marten store for the table ([ADR-0076](docs/adr/0076-an-entity-is-stored-under-its-full-name.md)):

```csharp
// The table of the likes, such as "shop.mt_doc_like_664886e3".
var likeTable = documents.Options.Schema.For<Like>();
```

We can also hand it our own Marten store:

```csharp
var inPostgres = new PostgresMemory(
    // Our own Marten store.
    documentStore,
    new EmptyWarps(),
    // Twenty commits at most run at once.
    new ProcessGuard(
        new SemaphoreSlim(20, 20)
    ),
    new ShopBlueprint()
);
```

We leave the store's connection lifetime at Marten's default, for the memory reads side by side through one session
([ADR-0060](docs/adr/0060-a-point-read-on-postgres-sends-one-command.md)).

We hand over the replica's Marten store first, and the replica answers the recall:

```csharp
var inPostgres = new PostgresMemory(
    // The replica: our recalls read here.
    replicaStore,
    // The primary: our branches read and commit here.
    primaryStore,
    new EmptyWarps(),
    new ProcessGuard(
        new SemaphoreSlim(20, 20)
    ),
    new ShopBlueprint()
);
```

A branch reads and commits on the primary, so a decision rests on current data. We map every entity alike in both
stores, and the primary creates every table for the replica. We make each warp of the primary's store, for a commit
asks its queries again ([ADR-0061](docs/adr/0061-a-postgres-memory-reads-on-a-replica.md)).

We do not want more commits at once than our database carries, if several processes write to it. Each process hands
its memory a `DatabaseGuard` of the same name:

```csharp
var inPostgres = new PostgresMemory(
    documentStore,
    new EmptyWarps(),
    // Twenty commits at most run at once, in all processes.
    new DatabaseGuard(
        NpgsqlDataSource.Create(connection),
        // Every process takes the turn of this name.
        "commits",
        20
    ),
    new ShopBlueprint()
);
```

One process commits as fast as with a `ProcessGuard`, and a process that stops gives its turn back. Each process
opens one connection for the turn beside its pool. If we know that
four processes run, we hand each a gate of five, `new SemaphoreSlim(5, 5)`, as a fourth argument
([ADR-0073](docs/adr/0073-a-turn-on-a-database-stays-with-the-process-that-uses-it.md)).

Pool sizes and settings: [ADR-0027](docs/adr/0027-a-postgres-memory-is-composed-from-a-connection-string.md),
[ADR-0017](docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md).

## Start a project

We start with one of two templates in `templates`:

| Command | Gives |
|---|---|
| `dotnet new apia -n Shop` | Two use cases, their tests and an `AGENTS.md` |
| `dotnet new apia-agents` | The `AGENTS.md` alone, for a project that exists |

We pack the templates and the packages from this repository:

```bash
# We pack Apia and its templates.
for project in Apia Apia.Ram; do
    dotnet pack src/$project -o packages
done
dotnet pack templates/Apia.Templates.csproj -o packages

# We tell dotnet where the packages are.
dotnet nuget add source "$PWD/packages" --name apia

# We install the templates.
dotnet new install packages/Apia.Templates.1.0.0.nupkg
```

Our coding agent reads `AGENTS.md` and copies the code beside it. If we already have an `AGENTS.md`, we keep ours.
Details:
[ADR-0063](docs/adr/0063-a-project-starts-from-a-template.md).

## Testing

We test a use case on a `RamMemory`. With `DeterminismVerifyingMemory` around it, our test fails if a query
answers differently the second time.

```csharp
// We set up a memory that asks each query twice.
var memory = new DeterminismVerifyingMemory(
    new RamMemory(
        new EntityBlueprint<User>(user => user.UserId)
    )
);

// We save a user to it.
await memory.CommitOrThrow(branch =>
    branch.Save(
        new User(userId, "alice")
    )
);
```

For a test, we first plant entities into the memory. A `Seed` is one entity, a `Scenario` is several.

```csharp
var ada = new User(Guid.NewGuid(), "Ada");
// We describe the situation: Ada, and a post of hers.
var adaGreets = new Scenario(
    new Seed<User>(ada),
    new Seed<Post>(
        new Post(
            Guid.NewGuid(),
            ada.UserId,
            "Hello",
            0,
            DateTime.UtcNow
        )
    )
);

// We put both into the memory.
await adaGreets.Plant(memory);
```

We put what belongs to an entity into its seed:

```csharp
// We define a post that belongs to a user.
public sealed class BelongingPost(string content)
    : IBelonging<User>
{
    public IPlantable Of(User user) =>
        new Seed<Post>(
            new Post(
                Guid.NewGuid(),
                user.UserId,
                content,
                0,
                DateTime.UtcNow
            )
        );
}

// We plant Ada together with two posts.
await new Seed<User>(
    ada,
    new BelongingPost("Hello"),
    new BelongingPost("Bye")
).Plant(memory);
```

If we need a situation often, we give it a name:

```csharp
// We name the situation: a user who said hello.
public sealed class GreetingUser(User user) : PlantableEnvelope(
    new Seed<User>(
        user,
        new BelongingPost("Hello")
    )
);
```

If we plant a seed under an id that we already stored, we replace what was there. Details:
[ADR-0029](docs/adr/0029-a-scenario-is-planted-beside-the-blueprint.md).

## Examples

| Example | Shows |
|---|---|
| [`examples/Timelines`](examples/Timelines) | Timelines with posts and tags, and a web page over every use case. |
| [`examples/ResourcePlanning`](examples/ResourcePlanning) | Managers plan employees, with scopes that read the memory. |
| [`examples/SocialNetwork`](examples/SocialNetwork) | Three bounded contexts in one memory. |

For each we have a test project, which runs every use case on RAM, File and Postgres.

```bash
dotnet run --project examples/Timelines.Web
```

We open the page at `http://127.0.0.1:5080`. It keeps its data in RAM and trusts every name, so we run it on our own
machine.

## More

We explain our words in [GLOSSARY.md](GLOSSARY.md), and our decisions in [docs/adr](docs/adr). We use the projects from
source. MIT, see [LICENSE](LICENSE).
