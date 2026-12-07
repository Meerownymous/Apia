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

```csharp
var greeting = (await recall.Vault<User>().Entity(id)).Match(
    user => $"Hello, {user.Username}",
    _    => "Nobody here by that id");
```

## Composing a memory

A memory is ready once constructed. Its configuration is the identities of the stored types, shared by
every backend:

```csharp
var identities = new EmptyIdentities().With(new UserId()).With(new PostId()).With(new CommentId());

var prototype  = new RamMemory(identities, new EmptyWarps());
var onDisk     = new FileMemory("/var/lib/myapp", identities, new EmptyWarps());
var inPostgres = new PostgresMemory(
    documentStore, identities, new EmptyWarps(), new ProcessGuard(new SemaphoreSlim(20, 20)));

public sealed class PostId : IIdentity<Post>
{
    public Guid Of(Post entity) => entity.PostId;
}
```

The Postgres guard admits as many commits at once as the connection pool carries
([ADR-0017](docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md)). The Marten
document store is configured to agree with the identities.

Give the connection string `Max Auto Prepare=32`. Npgsql then prepares the statements a memory sends
again and again, which made point reads 14 % faster and commits 6 % faster
([ADR-0021](docs/adr/0021-a-postgres-store-streams-and-saves-many-entities-at-once.md)):

```csharp
options.Connection("Host=db;Database=app;Username=app;Password=…;Max Auto Prepare=32");
```

## Queries

A query carries its own implementation. An aggregate yields many results, a projection one. The entity
types a query reads are recorded while it answers
([ADR-0018](docs/adr/0018-a-query-is-observed-and-a-warp-names-its-types.md)).

```csharp
public sealed record UserFeed(Guid UserId, int Limit) : IAggregateQuery<UserPostSummary>
{
    public IAsyncEnumerable<UserPostSummary> Results(IRecall recall) => ...;
}

await foreach (var summary in memory.Recall().Aggregate(new UserFeed(userId, 20)))
    Console.WriteLine(summary.Content);
```

The full query is [`tests/Apia.Tests/Query/UserFeed.cs`](tests/Apia.Tests/Query/UserFeed.cs). It runs
unchanged on every backend.

## Warps

The composition may give a backend a shorter way to a query's answer: a warp. The warp receives the
query, so a query keeps its values public, as the record above does. A warp names the entity types its
own statement reads. A query without a warp runs its own implementation.

```csharp
public sealed class PostgresUserFeed(IDocumentStore store) : IAggregateWarp<UserFeed, UserPostSummary>
{
    public IEnumerable<Type> ReadTypes() => [typeof(User), typeof(Post), typeof(Comment)];

    public IAsyncEnumerable<UserPostSummary> Results(UserFeed query, IRecall recall, IConditions conditions) => ...;
}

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

(await branch.Commit()).Match(
    committed => Log("saved"),
    stale     => Log(string.Join(", ", stale.Changes.Select(c => $"{c.EntityType.Name} {c.Id}"))));
```

A commit is `Stale` when an entity the branch read by id has changed since, or an id it read as empty
now holds one. A stale commit leaves the stores as they were. Reads through `All` and `Matching` are left out of the
comparison ([ADR-0004](docs/adr/0004-commit-protects-query-decisions-by-answer-comparison.md)).

Every commit is all or nothing. Two branches racing over one entity end as one `Committed` and one
`Stale` ([ADR-0009](docs/adr/0009-the-one-commit-step-is-the-mediums-own.md)).

## Scopes

A scope states what is visible, writable and deletable for one filter value, such as the signed-in user.

```csharp
public sealed class ConditionedAuthorScope : IScope<Post, Guid>
{
    public bool Includes(Post entity, Guid authorId)  => entity.AuthorId == authorId;
    public bool CanWrite(Post entity, Guid authorId)  => entity.AuthorId == authorId;
    public bool CanDelete(Post entity, Guid authorId) => entity.AuthorId == authorId;

    public OneOf<Expression<Func<Post, bool>>, None> Condition(Guid authorId)
        => (Expression<Func<Post, bool>>)(post => post.AuthorId == authorId);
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
var memory = new RamMemory(new EmptyIdentities().With(new UserId()).With(new PostId()), new EmptyWarps());
var branch = memory.Branches().Branch();
await branch.Save(new User(userId, "alice"));
await branch.Commit();
```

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
