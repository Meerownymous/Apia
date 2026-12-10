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
    IVault<T>           Vault<T>();
}

public interface IVault<T>
{
    Task<OneOf<T, NotFound>> Entity(Guid id);
    IAsyncEnumerable<T>      All();
    IAsyncEnumerable<T>      Matching(params Expression<Func<T, bool>>[] conditions);
}
```

`Entity` answers `OneOf<T, NotFound>`, unpacked with `Match`. `Matching` streams the entities that meet
every condition.

`recall.Entity<User>(id)`, `recall.All<User>()` and `recall.Matching<User>(user => …)` read through the vault
in one call, and a branch and a memory take the same three. This is the preferred way to read.

```csharp
var greeting = await recall.Entity<User>(id).Match(
    user => $"Hello, {user.Username}",
    _    => "Nobody here by that id");
```

## Composing a memory

A memory is ready once constructed. It takes the identities of the stored types, each id named once, and
every backend shares them:

```csharp
var identities = new EmptyIdentities()
    .With<User>(user => user.UserId)
    .With<Post>(post => post.PostId)
    .With<Comment>(comment => comment.CommentId);

var prototype  = new RamMemory(identities);
var onDisk     = new FileMemory("/var/lib/myapp", identities);
var inPostgres = new PostgresMemory("Host=db;Database=app;Username=app;Password=…", identities);
```

Identities can also be listed where the memory is made:

```csharp
var memory = new RamMemory(
    new IdentityFor<User>(user => user.UserId),
    new IdentityFor<Post>(post => post.PostId));
```

An id derived by hand implements `IIdentity<T>`, as in `With(new LikeIdentity())`. Ram and File take it as it is;
Postgres takes it with a document store of your own, below.

`IIdentities` answers the id of each type as an expression over the entity: Ram and File run it, and Postgres
also reads the id member from it
([ADR-0031](docs/adr/0031-an-identity-reaches-a-backend-as-an-expression.md)).

Each backend builds a memory from those identities:

```csharp
var prototype  = new RamMemory(
    new IdentityFor<User>(user => user.UserId),
    new IdentityFor<Post>(post => post.PostId));
var onDisk     = new FileMemory("/var/lib/myapp", new IdentityFor<User>(user => user.UserId));
var inPostgres = new PostgresMemory("Host=db;Database=app;Username=app;Password=…", new IdentityFor<User>(user => user.UserId));
```

Each memory over Postgres opens a pool of its own, so build one per process. An id derived by hand works on Ram
and File.

## Postgres

`new PostgresMemory(connection, identities)` configures Marten from the identities, creates and updates its
tables in Marten's default schema, and takes another schema as a second argument ahead of the identities. Make
one per process.

It runs on a pool of 20 connections with as many commits at once, and keeps 32 statements prepared. A
connection string naming `Maximum Pool Size` or `Max Auto Prepare` sets its own
([ADR-0027](docs/adr/0027-a-postgres-memory-is-composed-from-a-connection-string.md)).

A query that reads while it streams holds two connections, and the default pool carries 16 of those at once.
Gather the stream first, or name a wider pool.

Specialised stores and Marten settings of your own take a document store and a guard:

```csharp
var inPostgres = new PostgresMemory(
    documentStore, identities, new EmptyWarps(), new ProcessGuard(new SemaphoreSlim(20, 20)));
```

Configure that store so that its id members agree with the identities. The guard admits as many commits at
once as its connection pool carries
([ADR-0017](docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md)). Give its connection
string `Max Auto Prepare=32`, which made point reads 14 % faster and commits 6 % faster
([ADR-0021](docs/adr/0021-a-postgres-store-streams-and-saves-many-entities-at-once.md)).

## Queries

A query carries its own implementation. An aggregate yields many results, a projection one. The entity
types a query reads are recorded while it answers
([ADR-0018](docs/adr/0018-a-query-is-observed-and-a-warp-names-its-types.md)).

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
private and nests an envelope for its warps, which hands them over. A warp names the entity types its own
statement reads. A query without a warp runs its own implementation.

```csharp
public sealed class UserFeedQuery(Guid userId, int limit) : AggregateQueryEnvelope<UserPostSummary>(...)
{
    private readonly Guid userId = userId;
    private readonly int limit = limit;

    public abstract class WarpEnvelope : IAggregateWarp<UserFeedQuery, UserPostSummary>
    {
        // a public constructor takes the answer and the types its statement reads

        public IEnumerable<Type> ReadTypes() => read;

        public IAsyncEnumerable<UserPostSummary> Results(UserFeedQuery query, IRecall recall, IConditions conditions) =>
            answer(query.userId, query.limit, recall, conditions);
    }
}

public sealed class PostgresUserFeed(IDocumentStore store) : UserFeedQuery.WarpEnvelope(
    (userId, limit, recall, conditions) => ...,
    typeof(User), typeof(Post), typeof(Comment)
);

var warps = new EmptyWarps().With(new PostgresUserFeed(documentStore));
```

A warp answers within every scope: an aggregate's results pass the scope's inclusion rule, and a query
whose warp names a scoped type the scope cannot test in its answer answers through its own implementation
inside that scope ([ADR-0006](docs/adr/0006-scopes-hold-for-warps.md)). An aggregate warp narrows by the
conditions it is handed before any limit; behind a scope that states no condition for its result type,
the query answers itself.

An application's tests compose its warps into `VerifiedWarps`, which answers every warped question by
the query's own implementation as well and fails when the two answers differ or the query read a type
the warp leaves out.

## Branches

A branch is a unit of work. Its `Recall()` shows the staged changes over the committed state.

```csharp
public interface IBranch
{
    IRecall Recall();
    Task Save<T>(T entity);
    Task Delete<T>(Guid id);
    Task<OneOf<Committed, Stale>> Commit();
}
```

```csharp
var branch = memory.Branches().Branch();
await branch.Save(post with { LikeCount = post.LikeCount + 1 });

await branch.Commit().Switch(
    committed => Log("saved"),
    stale     => Log(string.Join(", ", stale.Changes.Select(c => $"{c.EntityType.Name} {c.Id}"))));
```

A commit is `Stale` when an entity the branch read by id has changed since, an id it read as empty
now holds one, or a stream through `All` or `Matching` or a query answering itself would now answer differently;
`stale.Answers` names each such question by its query. The commit asks a question again only where another commit
wrote a type it opened, beside the branch's own changes as they stood when it asked, and a stale commit leaves the
stores as they were ([ADR-0004](docs/adr/0004-commit-protects-query-decisions-by-answer-comparison.md),
[ADR-0038](docs/adr/0038-a-type-commit-is-written-with-the-commit.md)). A query is deterministic: one that reads a
clock or a random number answers Stale whenever it is asked again. Two answers are the same where they show the same
values, so an answer that shows none, such as a blob, answers Stale once another commit wrote its type.

Every commit is all or nothing. Two branches racing over one entity, or deciding on one answer, end as one
`Committed` and one `Stale` ([ADR-0009](docs/adr/0009-the-one-commit-step-is-the-mediums-own.md)).

## Scopes

A scope states what is visible, writable and deletable for one filter value, such as the signed-in user.

```csharp
public sealed class ConditionedAuthorScope : IScope<Post, Guid>
{
    public bool Includes(Post entity, Guid authorId)  => entity.AuthorId == authorId;
    public bool CanWrite(Post entity, Guid authorId)  => entity.AuthorId == authorId;
    public bool CanDelete(Post entity, Guid authorId) => entity.AuthorId == authorId;

    public OneOf<Expression<Func<Post, bool>>, None> Condition(Guid authorId) =>
        (Expression<Func<Post, bool>>)(post => post.AuthorId == authorId);
}

var scoped = new ScopeMemory<Guid>(
    memory, new EmptyWarps(), new EmptyScopes<Guid>().With(new ConditionedAuthorScope()), signedInUserId);
```

`Condition` hands the rule to the backend as an expression, or answers `None`. An id outside the scope reads as
`NotFound`. A branch throws `UnauthorizedAccessException` when it stages a save or delete the scope
denies.

## Backends

| Backend | Use for |
|---|---|
| `Apia.Ram` | Tests, prototypes, single-process state |
| `Apia.File` | Small apps, CLIs, dev environments, offline tools |
| `Apia.Postgres` | Production, multi-instance deployments |

## Testing

A use case under test takes a `RamMemory`:

```csharp
var memory = new RamMemory(new EmptyIdentities().With<User>(user => user.UserId));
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
public sealed class PostOfUser(string content) : IBelonging<User>
{
    public IPlantable Of(User user) =>
        new Seed<Post>(new Post(Guid.NewGuid(), user.UserId, content, 0, DateTime.UtcNow));
}

await new Seed<User>(ada, new PostOfUser("Hello"), new PostOfUser("Bye")).Plant(memory);
```

A situation that comes up often gets a name by wearing `PlantableEnvelope`:

```csharp
public sealed class GreetingUser(User user) : PlantableEnvelope(new Seed<User>(user, new PostOfUser("Hello")));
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

## More

The glossary is [CONTEXT.md](CONTEXT.md), the decisions are in [docs/adr](docs/adr). The projects are
consumed from source. MIT, see [LICENSE](LICENSE).
