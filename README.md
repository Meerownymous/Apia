# Apia

Write a use case once. Run it in RAM, on files or on Postgres.

Apia is a storage library for .NET 10, built of small objects that you compose.

## Why Apia?

Because your business logic shouldn't be tied to one storage technology. Apia strictly applies Clean Architecture
patterns, so you can build your complete business logic before you choose a storage technology.

Normally, we first choose between SQL, a document store or something else, and then build the use cases. With Apia,
every read and write goes through a single storage object: the **External Memory Pattern**.

### Start simple, and swap in the storage later

At the start, a memory in files is all we need. We can even stay in RAM if we want to build the business logic before we
think about persistence. When our app grows and gets closer to its release, we easily swap in SQL or another storage
technology that fits.

### The use case stays clean

![Storage technology settles in a storage-specific use case; with Apia, only data passes the memory](docs/images/comparison.svg)

With common storage patterns, details of the storage end up in our use case. Take this example: an author can pin three
posts at most, even if several people click at once.

![One rule, written for EF Core and again for files; with Apia, one use case serves both](docs/images/code.svg)

If we change the storage, we shouldn't have to write our use case again. With Apia, we write it once, and run it in RAM,
on files and on Postgres.

## A memory

We keep our entities in a memory. It has one side for reading and one for making changes:

```csharp
public interface IMemory
{
    // Only for reading.
    IRecall Recall();

    // For changes, and for the reads they need.
    IMemorizing Memorizing();

    // The same memory, limited to what the scopes let through.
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
    : IUseCase<PostsByAuthor.Wish, IReadOnlyList<PostsByAuthor.Entry>>
{
    // What Ada asks for: the posts of one author.
    public sealed record Wish(Guid AuthorId);

    // What she gets of each post. Our Post stays inside, so we can
    // change what we store, and only what she needs goes out.
    public sealed record Entry(string Content, DateTime PostedAt);

    // We read the posts that she wrote.
    public async Task<IReadOnlyList<Entry>> Run(Wish wish) =>
        await recall.Entities<Post>()
            .Matching(post => post.AuthorId == wish.AuthorId)
            .Select(post => new Entry(post.Content, post.PostedAt))
            .ToListAsync();
}
```

We read entities with a recall. `Matching` returns those that meet a condition, `Entity` returns one by its id, and
`All` returns every one. We don't write any table names or SQL.

`IUseCase` is a two-line interface that we write ourselves, as in
[`examples/Timelines`](examples/Timelines/UseCases/IUseCase.cs).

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

The blueprint names the entity and its id. That's all we have to set up.

## Write with a use case

> **Ada:** As a user, I want to post.\
> **Dev:** As a developer, I want the post stored, whole or never.

Here Ada wants to change something, so we give the use case an `IMemorizing`. `CommitOr` gives us a branch. We save to it,
and when the block ends, Apia writes all our changes at once:

```csharp
public sealed class PostCreation(IMemorizing memorizing)
    : IUseCase<PostCreation.Wish, OneOf<Done, Conflict>>
{
    // What Ada asks for: her text, posted under her name.
    public sealed record Wish(Guid AuthorId, string Content);

    // We save a new post, and commit when the block ends. Ada needs
    // no value back, so she gets Done. If somebody else was faster,
    // nothing is written and she gets a Conflict.
    public Task<OneOf<Done, Conflict>> Run(Wish wish) =>
        memorizing.CommitOr(
            async branch =>
            {
                var post = new Post(
                    Guid.NewGuid(),
                    wish.AuthorId,
                    wish.Content,
                    0,
                    DateTime.UtcNow
                );
                await branch.Save(post);
                return new Done();
            },
            new Conflict("Another change came first. Try again.")
        );
}
```

`Done` and `Conflict` come from [Replycate](https://github.com/Meerownymous/Replycate), a small package that Apia brings
along. It has the answers that most use cases share, and we write the reason of a refusal ourselves. If something fails
halfway and our block throws, Apia writes nothing. So we never end up with half a change in our storage.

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

    // When we read her posts, we find this one.
    Assert.Single(
        await new PostsByAuthor(memory.Recall())
            .Run(new(ada))
    );
}
```

## Switch from RAM to files to Postgres

The backend decides where the memory keeps our entities: in RAM, in files or in a database. We swap it in one line, and
our use cases stay as they are:

![The storage is swapped: storage-specific use cases are rewritten, use cases with Apia stay](docs/images/swap.svg)

Moving to another storage shouldn't break our use cases. With Apia, we swap the storage and we're done.

### One use case, three storages

![The same use case and the same memory above RAM, files and Postgres](docs/images/backends.svg)

Our use case doesn't have to deal with the technology of each storage. The memory does that for us, and we get the same
entities from all three. We only change the line that builds the memory:

```csharp
// We define the structure: our entities and their ids.
public sealed class ShopBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<User>(user => user.UserId),
    new EntityBlueprint<Post>(post => post.PostId)
);

// We set up a memory in RAM.
var prototype = new RamMemory(new ShopBlueprint());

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

Our app behaves the same on every backend ([ADR-0005](docs/adr/0005-every-backend-behaves-the-same.md)). So we can trust
the test above for Postgres too.

## Ask a bigger question with a query

> **Ada:** As a user, I want a feed of posts with their authors.\
> **Dev:** As a developer, I want to ask for it in one place.

For a feed, Ada needs posts, authors and comment counts together. We write such a question as a class, and call it a
query. If we want to ask for a bunch of entities, we create an **aggregate**:

```csharp
// We define the query: what it needs, and what we get.
public sealed class UserFeedQuery(Guid userId, int limit)
    : AggregateQueryEnvelope<UserPostSummary>(
        recall => ...
    );

// We ask it, and get one summary after the other.
await foreach (var summary in
    memory.Aggregate(new UserFeedQuery(userId, 20))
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

Apia already has a query for counts. On Postgres the database does the counting, and we don't write any SQL:

```csharp
// We ask it, and get one number.
var count = await memory.Recall()
    .Projection(
        new CountQuery<Post>(post => post.AuthorId == authorId)
    );
```

A count in a branch includes what we saved there, so it loads the posts once we have saved one. Details:
[ADR-0039](docs/adr/0039-a-query-its-warp-answers-is-a-question-too.md).

Apia also has a query for the newest entity of each key, such as the last post of each author:

```csharp
// PostedAt is a DateTimeOffset. A fourth value is a start:
// then we also get every post after it.
var newest = await memory
    .Aggregate(
        new NewestByKeyQuery<Post, Guid>(
            post => post.AuthorId,
            authorIds,
            post => post.PostedAt
        )
    ).ToListAsync();
```

Give the entity an index on key **and** moment, `post => new { post.AuthorId, post.PostedAt }`: without one that begins
with the key, Postgres reads every post of these authors. In a branch, ask before you save a post, because afterwards it
reads them all too ([ADR-0082](docs/adr/0082-a-count-needs-no-warp-of-its-own.md)).

A query is plain C#. So we can run it on every backend, and test it in RAM.

## Make the query fast with a warp

> **Ada:** As a user, I want my feed to load right away.\
> **Dev:** As a developer, I want to use one SQL statement on Postgres and still keep my query.

If there are many posts to read, Ada has to wait. With a warp, we answer the query with one fast statement.

![A count of 50,000 posts on Postgres: 49 ms by the query itself, 1.3 ms through a warp](docs/images/warp.svg)

On the left, we fetch every post to count them, while on the right we only fetch the finished count. The rings show both
times in slow motion, as measured in [Does this cost me performance?](#does-this-cost-me-performance).

The query still does what it did before, and it also passes its values to the warp as `Terms`:

```csharp
// The query passes its values to a warp, if there is one.
public sealed class UserFeedQuery(Guid userId, int limit)
    : AggregateQueryEnvelope<UserPostSummary>(
        new TermedAggregateQuery<UserFeedQuery.Terms, UserPostSummary>(
            new Terms(userId, limit),
            Feed
        )
    )
{
    // The values of the query, which its warp gets too.
    public sealed record Terms(Guid UserId, int Limit);

    // Without a warp, the query reads the feed in plain C#.
    private static IAsyncEnumerable<UserPostSummary> Feed(
        Terms terms,
        IRecall recall
    ) => ...;
}

// The warp answers the same query with one SQL statement.
// APIA7003_WarpRecall warns if it reads through its recall.
public sealed class PostgresUserFeedWarp(IDocumentStore store)
    : AggregateWarpEnvelope<UserFeedQuery.Terms, UserPostSummary>(
        // Use new IsInScope<User>(scopes) to narrow the reads.
        (terms, recall, scopes) => ...
    );

// We set up the memory in Postgres, and add the warp.
var memory = new PostgresMemory(
    connection,
    "shop",
    documents =>
        new PostgresUserFeedWarp(documents)
            .AsWarps(),
    new ShopBlueprint()
);
```

A projection gets its `Terms` through `TermedProjectionQuery`, and its warp inherits from `ProjectionWarpEnvelope`.

If a warp is made for the wrong terms, it never answers, and our query stays slow. So we let the build check our queries
and warps, with one of two packages:

| Package | A broken rule |
|---|---|
| `Apia.Snippers.Harsh` | fails the build |
| `Apia.Snippers.Tolerant` | is a warning |

The [rules](src/Apia.Snippers/README.md) each have a page.

We don't change anything in the use case. In tests, `AnswerVerifyingWarps` tells us if the warp and the query disagree.
Details: [ADR-0046](docs/adr/0046-a-warp-is-made-for-the-terms-of-its-query.md),
[ADR-0049](docs/adr/0049-a-warp-narrows-by-the-scopes-it-is-handed.md), [the analyzers](docs/design-rules.md#analyzers).

### Swapping the storage never breaks your use cases

![The storage of an optimized use case is swapped: three steps for a storage-specific use case, two with Apia](docs/images/swap-optimized.svg)

If we swap the storage, Ada's feed still works right away. We make it fast again with a new warp.

## Restrict the memory with a scope

> **Ada:** As a user, I want to keep my posts to myself.\
> **Dev:** As a developer, I want to write that rule once, for every use case.

If we want to limit which posts someone may read, write and delete, we create a scope:

```csharp
// We define the scope: authors only reach their own posts.
public sealed class AuthorScopes(Guid authorId) : ScopesEnvelope(
    new EntityScopes<Post>(post => post.AuthorId == authorId)
);
```

If we want different rules for reading and saving, we pass a function for each. If our scopes don't cover an entity, we
can read it, but a save or a removal throws.

With `Scoped` we put the scopes around the memory we have:

```csharp
// We put Ada's scope around the memory.
var scoped = memory.Scoped(new AuthorScopes(ada));
```

The result is a memory again. So we can give it to the same use cases, in the same place:

```csharp
// Ada reads her own posts.
var own = await new PostsByAuthor(scoped.Recall())
    .Run(new(ada));

// Bob's posts are outside the scope, so we get none.
var foreign = await new PostsByAuthor(scoped.Recall())
    .Run(new(bob));

// A post under Bob's name throws UnauthorizedAccessException.
await new PostCreation(scoped.Memorizing())
    .Run(new(bob, "Hello"));
```

### Several entities, several roles

![One use case over one memory: a user reads own posts, a supervisor those of the team, an admin every post](docs/images/scope.svg)

We write one use case for a user, a supervisor and an admin. In the picture, the scope lets through the posts that a
person may read, and the others burst when they hit it.

We write scopes for each entity, and put the ones that belong together in a bundle:

```csharp
// A user reaches their own posts and comments.
public sealed class UserScopes(Guid userId) : ScopesEnvelope(
    new AuthorScopes(userId),
    new CommenterScopes(userId)
);
```

We write three bundles: for an admin, a supervisor and a user. In one class, we pick the bundle for the person who is
signed in:

```csharp
// We pick the scopes by the role of the signed-in user.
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

When a request comes in, we give this memory to its use case:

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
{
    // We answer both outcomes here, at the edge of our app.
    return await new PostCreation(
        new SignedInMemory(memory, user)
            .Memorizing()
    ).Run(new(user.UserId, text))
        .Match(
            _ => Results.NoContent(),
            conflict => Results.Conflict(conflict.Content())
        );
});
```

When we write a use case, we don't have to think about roles. `PostsByAuthor` is the same for all three, but an admin
sees more than a user. For a new role, we add one line to the `switch`.

### Warps within a scope

Bob must not see Ada's posts, even if a warp answers his query. So Apia gives each warp the scopes, and the warp only
reads what they let through.

In SQL, we read from the rows that the scope lets through. If no scope covers an entity, we get all of its rows:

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

We list the warps once, where we build the memory. `Scoped` takes them along
([design rules](docs/design-rules.md#a-shared-parameter-becomes-a-decorator),
[ADR-0049](docs/adr/0049-a-warp-narrows-by-the-scopes-it-is-handed.md)).

## Let two people write at once

> **Ada and Bob:** As users, we want to like the same post at the same moment.\
> **Dev:** As a developer, I don't want to lose either like.

If Ada and Bob save at the same moment, one change could get lost. So if Bob was faster, Apia writes nothing for Ada,
and her commit is `Stale`. Then we run the use case again. We choose what we get in its place:

| We write | If the commit is `Stale` |
|---|---|
| `await memory.CommitOr(async branch => …, new Conflict(…))` | It returns the answer that we name. |
| `await memory.Commit(async branch => …)` | It returns `Stale`, which names what changed. |

Both return a value, and APIA7002_UnreadCommit warns us if nothing reads it. If we open a branch ourselves, we call
`branch.CommitOr(…)` or `branch.Commit()`. We read an entity the same way:

```csharp
// We get the post, or the answer that we name.
OneOf<Post, NoSuchPost> answer = await recall.Entities<Post>()
    .EntityOr(postId, new NoSuchPost(postId));
```

We pass such an answer on up to the edge of our app, for example an endpoint. There we make a status of it. Details:
[design rules](docs/design-rules.md#outcomes),
[ADR-0004](docs/adr/0004-commit-protects-query-decisions-by-answer-comparison.md).

## Does this cost me performance?

> **Ada, and many like her:** As users, we want our posts to load right away.\
> **Dev:** As a developer, I want to know what it costs me to choose my storage freely.

**First, what we get:**

| We want to | With Apia |
|---|---|
| Start a new application | We set up almost nothing, and focus on our business logic. |
| Test our use cases | We run them in RAM, so it is easy and fast. |
| Scale when we need to | We switch the storage, and keep our use cases. |
| Speed up a slow query | We write a warp, and change nothing else. |

**Then, what we pay:** little to nothing. On Postgres, Apia reads a post faster than EF Core and counts all posts just
as fast. Saves, changes and the count of one author's posts reach 84 to 99 percent of EF Core's speed.

### Next to EF Core and Dapper

![Reads, saves, changes and counts in one second with Apia, EF Core and Dapper, among 5 million posts](docs/images/versus.svg)

We ran the same five tasks on the same Postgres, eight requests at a time, without a pause. If two changes come at once,
all three let one of them win, so no change is lost. Apia answers the counts through warps.

### One Postgres goes a long way

![One Postgres is under 1% busy with a small social network, 2% with a medium and 11% with a large one](docs/images/apps.svg)

By our measurements, one Postgres on a laptop can handle the busiest time of a social network with 250,000 people a day.
A team tool needs less than one percent of it.

### Our data grows, and our app stays fast

![Postgres at 50,000, 1 million and 5 million posts: reads, commits and counts](docs/images/growth.svg)

With a hundred times as many posts, Postgres still saves two thirds as many per second. Counting all of them then takes
6.4 s, but only 73 ms through a warp. So if our users often ask for a count, we write a warp.

### Start small, and switch when we need to

![Reads and commits in one second, with RAM, files and Postgres side by side](docs/images/load.svg)

We test in RAM, where 10,000 saves take about 0.14 s. We start with files, and move to Postgres when many people write.
Each commit to files costs one flush to disk, so files are the slowest at saving.

### All the numbers

| Per second, 50 000 posts | Apia | EF Core | Dapper |
|---|---|---|---|
| Read a post by id | 19 500 | 16 400 | 17 200 |
| Save a new post | 9 370 | 9 550 | 9 980 |
| Read a post, change it, save it | 5 630 | 5 960 | 6 210 |
| Count all posts | 1 410 | 1 390 | 1 400 |
| Count the posts of one author | 14 000 | 16 400 | 17 200 |

| Per second, 5 million posts | Apia | EF Core | Dapper |
|---|---|---|---|
| Read a post by id | 13 500 | 10 200 | 12 400 |
| Save a new post | 6 420 | 7 570 | 8 830 |
| Read a post, change it, save it | 3 200 | 3 800 | 3 980 |
| Count all posts | 16 | 16 | 16 |
| Count the posts of one author | 8 060 | 8 130 | 8 270 |

| Per second, 50 000 posts | RAM | File | Postgres |
|---|---|---|---|
| Read a post by id | 401 000 | 22 800 | 19 500 |
| Save a new post | 74 000 | 230 | 9 370 |
| Read a post, change it, save it | 49 100 | 204 | 5 630 |

| One count of all posts on Postgres | 50 000 posts | 1 million | 5 million |
|---|---|---|---|
| The query by itself | 49 ms | 1 s | 6.4 s |
| Through its warp | 1.3 ms | 14 ms | 73 ms |

We measured on one laptop: Release, Postgres 16 in Docker on macOS. The numbers for RAM, files and the single counts
come from an earlier run. These decisions are behind the numbers:
[ADR-0017](docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md),
[ADR-0023](docs/adr/0023-a-file-commit-is-one-frame-of-the-directorys-log.md),
[ADR-0038](docs/adr/0038-a-decision-rests-on-the-revisions-of-its-entities.md),
[ADR-0069](docs/adr/0069-postgres-commits-that-wait-together-write-as-one.md).

We can [measure it again](measurements/Comparison), in a database that the program creates and drops:

```bash
cd measurements/Comparison
POSTGRES="Host=localhost;Database=apia;Username=apia;Password=apia"
dotnet run -c Release -- "$POSTGRES" 50000
```

### One memory writes to one primary

Each commit is one transaction on one database primary. If we need more writes than one primary can handle, across
regions or shards, one memory is too small ([ADR-0008](docs/adr/0008-four-seams-one-transaction.md)).

---

## Branches and stale commits

We collect our changes in a branch, and commit them together.

```csharp
public interface IBranch
{
    // We read what is stored, with our changes on top.
    IRecall Recall();

    // We collect changes. Nothing is written yet.
    Task Save<T>(T entity);
    Task Delete<T>(Guid id);

    // We ask for the id of an entity.
    Guid Id<T>(T entity);

    // We write all changes at once, or find out we are stale.
    Task<OneOf<Committed, Stale>> Commit();
}
```

```csharp
// We open a branch and read the post through it.
var branch = memory.NewBranch();
var found = await branch.Entities<Post>()
    .Entity(postId);

// We change the post, or do nothing if there is none.
await found.Match(
    post => branch.Save(post with { Content = "Hello again" }),
    _ => Task.CompletedTask
);

// We commit, and handle both outcomes.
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

If somebody changed what our branch has read, we would decide on old data. So our commit is `Stale`, and Apia writes
nothing. Details: [ADR-0004](docs/adr/0004-commit-protects-query-decisions-by-answer-comparison.md),
[ADR-0038](docs/adr/0038-a-decision-rests-on-the-revisions-of-its-entities.md).

## Modelling

| We have | We model it as |
|---|---|
| A decision | Read its entities by id through the branch. The commit protects them. |
| A bounded context | A scope over the one memory ([ADR-0045](docs/adr/0045-an-application-keeps-one-memory-and-a-context-is-a-scope.md)). |
| A rule that must hold | A separate entity that every writer reads by id and saves. |
| A fact that exists once | An entity whose id is derived from its natural key. |
| A statistic | A query that counts facts. |
| A `Stale` commit | Run the use case again on a new branch. |
| An application | One memory, composed once, with a blueprint for every entity. |

### Hot entities

If many users change the same entity at once, one of them wins, and all others are `Stale`. We call such an entity hot.
So that our users don't have to wait for each other, we spread their changes over many entities:

| We have | We model it as |
|---|---|
| A limited supply | One entity per unit: 100 seats are 100 entities. |
| A unique name | A claim whose id is derived from the name. |
| A count without a limit | One fact per event, and a query that counts them. |

Our build helps us notice a hot entity early. If we write this line, it warns us with APIA7001_AccumulatingMember:

```csharp
// Everybody who likes the post changes this one entity.
await branch.Save(post with { Likes = post.Likes + 1 });
```

If only one person changes the entity, as with a cart, we suppress the warning and say why. Details:
[ADR-0062](docs/adr/0062-the-package-warns-of-a-hot-entity.md).

We measured on Postgres how many likes per second we can save. We compared two ways: all writers change the same post,
or each like is a separate fact:

| Writers | 1 | 8 | 64 |
|---|---|---|---|
| All change the same post | 622 | 316 | 27 |
| Each saves a fact | 419 | 1 843 | 1 880 |

No like got lost either way. When 64 writers changed the same post, 98 of 100 commits were `Stale`, and we ran them
again. With facts, no commit was `Stale`, and a warp counts them 1 067 times per second.
[`examples/SocialNetwork`](examples/SocialNetwork) shows how: we count with `CountQuery`
([#66](https://github.com/Meerownymous/Apia/issues/66)), and our stores only keep the likes and don't count them
([ADR-0008](docs/adr/0008-four-seams-one-transaction.md)).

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
[ADR-0043](docs/adr/0043-an-index-stands-in-the-blueprint-beside-the-id.md).


### Indexes

We add an index for every member that our conditions filter by.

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

An index makes our reads faster, and the answer stays the same. On Postgres an indexed member gets its own column, so a
warp can count with just the index. Details:
[ADR-0043](docs/adr/0043-an-index-stands-in-the-blueprint-beside-the-id.md),
[ADR-0064](docs/adr/0064-an-indexed-member-has-a-column-on-postgres.md).

### Blobs

If we want to save raw data of any size, such as a picture, we create a blob. We call the entity that
describes it the details. The blueprint says which entity has blobs, and stays the same on every backend:

```csharp
// Each poster comes with a picture.
new EntityBlueprint<Poster>(poster => poster.PosterId)
    .WithBlobs()
```

We save and read the picture together with its details:

```csharp
// We save a picture together with its details.
await branch.SaveBlob(poster, picture);

// We read the blob: the details and the picture.
var found = await recall.Blobs<Poster>()
    .Entity(posterId);

// We say what the caller gets if there is no such blob.
var answer = await recall.Blobs<Poster>()
    .EntityOr(posterId, new NoSuchPoster(posterId));

// We only search the details.
var nightly = recall.Entities<Poster>()
    .Matching(each => each.Title == "Night");
```

If a caller needs the picture but not the whole `Poster`, we map the details. The raw data stays the same:

```csharp
// The caller gets the picture and its title, without the id.
var titled = blob.Mapped(poster => new Titled(poster.Title));
```

We read and search the details like every other entity. Each memory has its own place for the raw data, which we call
its contents:

| Memory | Where the raw data lies |
|---|---|
| `RamMemory` | In the process |
| `FileMemory` | In the folder `contents` of its directory |
| `PostgresMemory` | In a table of its schema |

Big raw data often comes in pieces, for example from a browser. We save the same blob once for each piece:

```csharp
// The piece begins at this byte. The size is that of all pieces.
await branch.SaveBlob(
    poster,
    new PartialContent(piece, from, blobSizeBytes)
);
```

The pieces may come in any order, at the same time and more than once, so we just send a missing one again. As soon as
every byte is there, we read the new picture, and until then the old one. Each piece needs the same details and the same
size.

A new poster is only found once its picture is whole. If we want to tell a missing piece from a missing poster, we name
two answers:

```csharp
// We say what the caller gets if the picture is not whole yet.
var answer = await recall.Blobs<Poster>()
    .EntityOr(
        posterId,
        new NoSuchPoster(posterId),
        new IncompletePoster(posterId)
    );
```

If the connection breaks, we ask which bytes are still missing:

```csharp
// We pass the details and the size that we save each piece with.
var missing = await memory.Recall()
    .Projection(
        new MissingBytesQuery<Poster>(id, poster, blobSizeBytes)
    );

// We save these bytes again. No range means the blob is whole.
foreach (var range in missing)
    Console.WriteLine($"{range.LengthBytes} bytes from {range.From}");
```

If somebody changes the details while we commit the last piece, their change stays, and no piece is lost. We can ask for
the missing bytes and save them again. The blob then gets the details that we saved with its pieces.

Two different files for one poster can have the same size. Apia only tells them apart by the details, so we add
something that marks the file:

```csharp
public sealed record Poster(
    Guid PosterId, string Title, string FileHash
);
```

If we want the raw data somewhere else, we choose the contents ourselves. On Postgres we do this if many people stream
large files at once, because each stream keeps a connection of the memory busy:

```csharp
new EntityBlueprint<Poster>(poster => poster.PosterId)
    .WithBlobs(
        // At most ten connections, in a separate pool.
        new PostgresContents(connection, "shop", poolSize: 10)
    )
```

If we want the raw data in S3 or in Azure Blob Storage, we add the package `Apia.S3` or `Apia.Azure`. The bucket or the
container must exist, and nothing else in the app changes:

```csharp
// The pictures lie in a bucket of S3.
new EntityBlueprint<Poster>(poster => poster.PosterId)
    .WithBlobs(new S3Contents(s3, "posters"));

// Or they lie in a container of Azure.
new EntityBlueprint<Poster>(poster => poster.PosterId)
    .WithBlobs(new AzureContents(container));
```

If many people send large files at once, we let the browser send them straight to S3. First we give it a URL. The
transfer names the bucket, and says how long a URL stays valid:

```csharp
// The URLs of this transfer stay valid for ten minutes.
var direct = new S3Transfer(
    s3, "posters", TimeSpan.FromMinutes(10)
);

// The browser sends the file to place.Url with PUT.
var place = direct.SendingPlace();
```

Then the browser tells us that it is done, and we save the blob as always. S3 copies the file itself:

```csharp
// Only now the file belongs to the poster. If the browser sent
// nothing, or too long ago, we get a NoSuchFile.
var content = await direct.SentContent(place.Id);
return await content.Match<Task<IResult>>(
    async sent =>
    {
        await branch.SaveBlob(poster, sent);
        return await branch.Commit()
            .Match(
                committed => Results.Ok(),
                stale => Results.Conflict()
            );
    },
    missing => Task.FromResult(Results.NotFound())
);
```

The browser can also load the picture straight from S3. Only who may read the blob learns its location:

```csharp
// Where the picture of this poster lies.
var location = await memory.Recall()
    .Projection(new RawDataLocationQuery<Poster>(id));

// The browser loads the picture from a URL with GET. Without a
// single location, it loads the picture through our app.
return location.Match(
    found => Results.Redirect(
        direct.RawDataUrl(found).Url.AbsoluteUri
    ),
    missing => Results.NotFound(),
    incomplete => Results.NotFound(),
    pieces => Results.Redirect($"/posters/{id}/picture")
);
```

On Azure it is an `AzureTransfer(container, lifetime)`, and the browser adds the header `x-ms-blob-type: BlockBlob` to
its PUT. A few things to know:

| Topic | What holds |
|---|---|
| CORS | The bucket or the storage account must allow PUT and GET from the address of the web page |
| Permission | On S3 the app needs `s3:ListBucket`, because S3 answers 403 for a missing file without it |
| Size | A file has at most about 5 GB, and if the connection breaks, the browser starts over |
| URL | Anyone who has the URL can use it until it expires |
| Sending the URL | Use `Url.AbsoluteUri` or JSON. As a text, `Url` leaves out its signature, so that no log contains it |
| Leftovers | Saving a sent file also looks at the 100 oldest ones, and removes those whose URL expired more than a day ago |
| Another storage | If the blueprint names another contents, the bytes pass through the app, and `RawDataUrl` finds nothing |
| Pieces | A blob saved in pieces has no single location, and the query answers `NoSingleLocation` |
| Tests | We test this with MinIO and Azurite, and not yet with S3 and Azure themselves |

An app reads raw data with `RawData()`. `WriteTo` is for Apia, which calls it when we save a blob. We only implement it
if we write our own content and it can reach the contents without a stream.

Details: [ADR-0096](docs/adr/0096-a-browser-sends-raw-data-to-the-storage.md),
[ADR-0092](docs/adr/0092-raw-data-lies-in-s3-or-azure.md), [ADR-0048](docs/adr/0048-a-blobs-details-are-an-entity.md),
[ADR-0033](docs/adr/0033-a-memory-is-composed-of-blueprints.md), [ADR-0091](docs/adr/0091-an-app-only-saves-a-blob.md).

### A seldom written entity is read once

If we read all posts all day but only write one now and then, we mark them as seldom written. The memory then remembers
all posts until a commit writes one.

```csharp
// The memory remembers all posts until a commit writes one.
new EntityBlueprint<Post>(post => post.PostId)
    .SeldomWritten()
```

On Postgres, a read of all 1,000 posts now takes 0.55 ms instead of 2.6 ms. The memory only asks how many commits wrote
posts. The store of posts counts the commits that write into it, so all other commits cost nothing extra.

If another memory on the same storage wrote posts without counting them, our memory would return old posts. So every
memory on that storage marks posts as seldom written:

```csharp
// A memory without the mark would write without counting.
var posts = new EntityBlueprint<Post>(post => post.PostId)
    .SeldomWritten();
var reading = new PostgresMemory(connection, posts);
var writing = new PostgresMemory(connection, posts);
```

Details: [ADR-0071](docs/adr/0071-a-commit-counts-the-commits-of-each-entity.md).

### A condition the storage cannot translate

If we want the posts longer than 100 characters, we ask for `post.Content.Length > 100`. The storages can't all
translate that in the same way, so the read stops with a message that names this part. If we let posts allow unwarped
filtering, the memory checks that part in our process:

```csharp
// We let our process check what the storage can't.
new EntityBlueprint<Post>(post => post.PostId)
    .AllowingUnwarpedFiltering()

// The storage filters by author, our process by length.
recall.Entities<Post>()
    .Matching(post =>
        post.AuthorId == authorId && post.Content.Length > 100
    )
```

The storage still filters by every part joined with `&&` that it can translate. Without such a part, it reads all posts:
with 50,000 on Postgres, that takes 45 ms, compared to 13 ms for the posts of one author. If a read gets too slow, we
give its query a warp.

Details: [ADR-0074](docs/adr/0074-an-entity-allows-unwarped-filtering-in-its-blueprint.md),
[ADR-0016](docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md).

## Health check

If our server has a health check, it can ask our memory whether its storage answers. We name any of our entities, and
Apia looks for one of them:

```csharp
// We get true, or the exception that says what is wrong.
var reachable = await memory.Recall()
    .Projection(new IsBackendReachableQuery<Post>());
```

We do the same on every backend, and need no second connection, which could still answer when our memory can't. In files,
a deleted directory is no failure, because the read creates it again. In a new Postgres database, the first check also
creates a table, so a short time limit may fail once. With a replica, we ask the primary through
`memory.NewBranch().Recall()`.

```csharp
// A step of a use case with Eluvion. We get Done, or the exception
// that says what is wrong, after three seconds at the latest.
new AnswerInTime<Post>(
    memory.Recall(),
    TimeSpan.FromSeconds(3),
    TimeProvider.System
)
```

## Postgres

`new PostgresMemory(connection, blueprints)` creates its tables and indexes. We create one memory per process.

We can also give it our own warps and stores:

```csharp
var inPostgres = new PostgresMemory(
    connection,
    // The schema in the database.
    "shop",
    // The warps that answer our queries.
    documents =>
        new PostgresUserFeedWarp(documents)
            .AsWarps(),
    // A store of our own, for one entity.
    new AsChangeStagingStores<IDocumentSession, AuditEntry>(
        session => new AuditStore(session)
    ),
    // The structure: our entities and their ids.
    new ShopBlueprint()
);
```

A table is named after its entity, followed by eight digits that stand for the name with its namespace. A warp in SQL
asks the Marten store for the table ([ADR-0076](docs/adr/0076-an-entity-is-stored-under-its-full-name.md)):

```csharp
// The table of the likes, such as "shop.mt_doc_like_664886e3".
var likeTable = documents.Options.Schema.For<Like>();
```

We can also give it our own Marten store:

```csharp
var inPostgres = new PostgresMemory(
    // Our own Marten store.
    documentStore,
    new EmptyWarps(),
    // At most twenty commits run at once.
    new ProcessGuard(new SemaphoreSlim(20, 20)),
    new ShopBlueprint()
);
```

Each entity has to use the same id there as in its blueprint. Otherwise its first use throws
`InvalidOperationException`.

We leave the store's connection lifetime at Marten's default, because the memory runs several reads at once through one
session ([ADR-0060](docs/adr/0060-a-point-read-on-postgres-sends-one-command.md)).

If we have a replica, we pass its Marten store first. Then our recalls read from the replica:

```csharp
var inPostgres = new PostgresMemory(
    // The replica: our recalls read here.
    replicaStore,
    // The primary: our branches read and commit here.
    primaryStore,
    new EmptyWarps(),
    new ProcessGuard(new SemaphoreSlim(20, 20)),
    new ShopBlueprint()
);
```

A branch reads and commits on the primary, so our decisions are based on current data. We map every entity in the same
way in both stores, and the primary creates every table for the replica. We create each warp from the primary's store,
because a commit asks its queries again ([ADR-0061](docs/adr/0061-a-postgres-memory-reads-on-a-replica.md)).

If several processes write to our database, they could run more commits at once than it can handle. So each process
gives its memory a `DatabaseGuard` with the same name:

```csharp
var inPostgres = new PostgresMemory(
    documentStore,
    new EmptyWarps(),
    // At most twenty commits run at once, in all processes.
    new DatabaseGuard(
        NpgsqlDataSource.Create(connection),
        // All processes share the turns under this name.
        "commits",
        20
    ),
    new ShopBlueprint()
);
```

One process commits as fast as with a `ProcessGuard`, and a process that stops gives its turn back. Each process opens
one extra connection for the turn, outside its pool. If we know that four processes run, we give each guard a gate of
five, `new SemaphoreSlim(5, 5)`, as a fourth argument
([ADR-0073](docs/adr/0073-a-turn-on-a-database-stays-with-the-process-that-uses-it.md)).

Pool sizes and settings: [ADR-0027](docs/adr/0027-a-postgres-memory-is-composed-from-a-connection-string.md),
[ADR-0017](docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md).

## Use cases as chains with Eluvion

If a use case has many steps, we can write it as a chain with [Eluvion](https://github.com/Meerownymous/Eluvion). The
package `Apia.Eluvion` has the steps that write through a branch. [Two of our examples](#examples) use them:

```csharp
public sealed class PostTagging(IMemorizing memorizing)
    : UseCaseEnvelope<
        PostTagging.Wish,
        OneOf<Done, NoSuch<Guid>, Conflict>
    >(wish =>
    {
        // Each run opens its own branch, so we can run it again.
        var branch = memorizing.NewBranch();
        return wish
            // If there is no such post, the chain ends here.
            .VerifiedAgainst(new UnknownPost(branch))
            .Craft(new WishAsTag())
            // We stage the tag.
            .Effect(new InBranch<Tag>(branch))
            // We commit. If we are too late, we say why.
            .CraftOrElse(
                new CommittedBranch(
                    branch,
                    new Conflict("The post changed in the meantime.")
                ),
                (_, conflict) => conflict
            );
    })
{
    public sealed record Wish(Guid PostId, string Label);
}
```

| Step | What it does |
|---|---|
| `new InBranch<Tag>(branch)` | Stages an entity to be saved. |
| `new DeletionsInBranch<Tag>(branch)` | Stages entities to be deleted. |
| `new AnswerInTime<Tag>(recall, limit, time)` | Reads once, and returns `Done` or throws after the limit. |
| `new CommittedBranch(branch, conflict)` | Commits, and returns `Done` or the `Conflict` we give it. |
| `new CommittedBranch<Guid>(branch, conflict)` | Commits, and returns the value, such as a new id, or the `Conflict`. |

If our use case has no other refusal, the commit is the last step:

```csharp
return wish
    .Craft(new WishAsTag())
    .Effect(new InBranch<Tag>(branch))
    .Craft(
        new CommittedBranch(
            branch,
            new Conflict("The post changed in the meantime.")
        )
    );
```

The value before `CommittedBranch` has to be a class, because a struct, such as a `Guid`, doesn't compile there. Like
`Done`, `Conflict` comes from Replycate, and we write its reason ourselves, so nothing stored gets out. Apia itself
doesn't need Eluvion. Details: [design rules](docs/design-rules.md#eluvion).

## Start a project

We start with one of two templates in `templates`:

| Command | Gives |
|---|---|
| `dotnet new apia -n Shop` | Two use cases, their tests and an `AGENTS.md` |
| `dotnet new apia-agents` | Only the `AGENTS.md`, for an existing project |

We pack the templates and the packages from this repository:

```bash
# We pack Apia, its storages, its rules and its templates.
for project in Apia Apia.Ram Apia.File Apia.Postgres \
    Apia.S3 Apia.Azure Apia.Eluvion Apia.Snippers; do
    dotnet pack src/$project -o packages
done
dotnet pack templates/Apia.Templates.csproj -o packages

# We tell dotnet where the packages are.
dotnet nuget add source "$PWD/packages" --name apia

# We install the templates.
dotnet new install packages/Apia.Templates.1.0.0.nupkg
```

Our coding agent reads `AGENTS.md` and copies the code next to it. If we already have an `AGENTS.md`, we keep ours.
Details: [ADR-0063](docs/adr/0063-a-project-starts-from-a-template.md).

## Testing

We test a use case on a `RamMemory`. If we wrap it in a `DeterminismVerifyingMemory`, our test fails if a query gives a
different answer the second time.

```csharp
// We set up a memory that asks each query twice.
var memory = new DeterminismVerifyingMemory(
    new RamMemory(new EntityBlueprint<User>(user => user.UserId))
);

// We save a user to it.
await AssertMemory.Commits(() =>
    memory.Commit(branch => branch.Save(new User(userId, "alice")))
);
```

Does our app still answer if the storage hangs? A `SilentMemory` never ends a read or a commit, so our test meets the
time limit:

```csharp
// We get a memory whose storage hangs.
var silent = new SilentMemory(
    new RamMemory(new EntityBlueprint<User>(user => user.UserId))
);
```

These classes check what a memory answers. The template `apia` brings them along:

| We write | It fails |
|---|---|
| [`AssertBranch.Commits`](tests/Apia.Test.Shared/AssertBranch.cs), `AssertMemory.Commits` | If the commit is `Stale`, with the names of what changed |
| [`AssertRecall.Finds`](tests/Apia.Test.Shared/AssertRecall.cs), `AssertMemory.Finds`, `AssertBranch.Finds` | If there is no entity with the id. Else we get the entity |

For a test, we first plant entities into the memory. A `PlantableEntity` is one, a `Scenario` is several.

```csharp
var ada = new User(Guid.NewGuid(), "Ada");
// We describe the situation: Ada, and a post of hers.
var adaGreets = new Scenario(
    new PlantableEntity<User>(ada),
    new PlantableEntity<Post>(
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

We put what belongs to an entity into its `PlantableEntity`:

```csharp
// We define a post that belongs to a user.
public sealed class BelongingPost(string content)
    : IBelonging<User>
{
    public IPlantable Of(User user) =>
        new PlantableEntity<Post>(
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
await new PlantableEntity<User>(
    ada,
    new BelongingPost("Hello"),
    new BelongingPost("Bye")
).Plant(memory);
```

If we need a situation often, we give it a name:

```csharp
// We name the situation: a user who said hello.
public sealed class GreetingUser(User user) : PlantableEnvelope(
    new PlantableEntity<User>(
        user,
        new BelongingPost("Hello")
    )
);
```

If we plant an entity with an id that is already stored, it replaces what was there. Details:
[design rules](docs/design-rules.md#scenario).

## Examples

| Example | Shows |
|---|---|
| [`examples/Timelines`](examples/Timelines) | Timelines with posts and tags, and a web page over every use case. |
| [`examples/ResourcePlanning`](examples/ResourcePlanning) | Managers plan employees, with scopes that read the memory. |
| [`examples/SocialNetwork`](examples/SocialNetwork) | Three bounded contexts in one memory. |
| [`examples/Timelines.Eluvion`](examples/Timelines.Eluvion) | Use cases of Timelines as chains, over the same entities. |
| [`examples/SocialNetwork.Eluvion`](examples/SocialNetwork.Eluvion) | Use cases of SocialNetwork as chains, over the same entities. |

Each example has a test project that runs every use case on RAM, File and Postgres.

```bash
dotnet run --project examples/Timelines.Web
```

We open the page at `http://127.0.0.1:5080`. It keeps its data in RAM and lets everyone in under any name, so we only
run it on our own machine.

## More

[GLOSSARY.md](GLOSSARY.md) explains our terms, and [docs/adr](docs/adr) our decisions. We use the projects from source.
The license is MIT, see [LICENSE](LICENSE).
