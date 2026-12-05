# Apia

A storage abstraction for .NET 9. A use case is written against one container — `IMemory` — and neither
knows nor cares which backend holds the entities. Swapping the storage technique, and faking it wholesale
in tests, is a change of composition and nothing else.

A memory has two sides, and a use case is given one: `IRecall` to read, `IBranches` to write. What a
writing use case reads, it reads through its branch, so its commit can protect every decision it took —
[ADR-0007](docs/adr/0007-writing-has-its-own-entry.md).

---

## The two sides

```csharp
public interface IMemory
{
    IRecall   Recall();
    IBranches Branches();
}
```

## The read surface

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

`Entity` returns `OneOf<T, NotFound>`: no `null`, no `KeyNotFoundException`. Both outcomes are unpacked
by `Match`, so the absent case is answered where the read happens:

```csharp
var greeting = (await recall.Vault<User>().Entity(id)).Match(
    user => $"Hello, {user.Username}",
    _    => "Nobody here by that id");
```

`Matching` is the single channel through which a backend pushes filtering into its own query language.
It takes several conditions, so everything which narrows one read goes down it together — a caller's
condition and the condition a scope states alike.

---

## Composing a memory

A memory is finished the moment it is constructed. There is no build step to forget. Its whole
configuration is the identities of the stored types, which are backend-neutral and reused everywhere:

```csharp
var identities = new EmptyIdentities().With(new UserId()).With(new PostId()).With(new CommentId());

var prototype  = new RamMemory(identities, new EmptyOverrides());
var onDisk     = new FileMemory("/var/lib/myapp", identities, new EmptyOverrides());
var inPostgres = new PostgresMemory(
    documentStore, identities, new EmptyOverrides(), new ProcessGuard(new SemaphoreSlim(20, 20)));
```

A Postgres memory is given the turn its commits take: as many serializable transactions at once as the
connection pool carries. Asking for more than that turns a refused transaction into a wait for a
connection, and 64 units of work committing through a pool of 40 answer 1 672 commits a second where
the turn is as wide as the pool and 23,9 where it admits all 64 — see [ADR-0017](docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md).

An identity says where an entity keeps its id:

```csharp
public sealed class PostId : IIdentity<Post>
{
    public Guid Of(Post entity) => entity.PostId;
}
```

Starting on `RamMemory` costs nothing, and moving to disk or to SQL touches the composition and no use
case. Both sides come from that one composition, over one set of stores, so a commit through the write
entry is visible through the recall:

```csharp
var showsATimeline = new ShowsATimeline(prototype.Recall());
var postsAnEntry   = new PostsAnEntry(prototype.Branches());
```

---

## Queries

A query states the type it returns, names the entity types it reads, and carries its own
implementation, reading through whatever memory it is handed. Nothing is registered, so forgetting a
registration is not a class of bug that exists, and the compiler rejects a query paired with the wrong
result type.

```csharp
public interface IAggregateQuery<T>
{
    IEnumerable<Type> ReadTypes();
    IAsyncEnumerable<T> Results(IRecall recall);
}

public interface IProjectionQuery<T>
{
    IEnumerable<Type> ReadTypes();
    Task<T> Result(IRecall recall);
}
```

An aggregate returns many results; a projection returns exactly one computed result. The recall a
query answers through exposes the vaults of the types it named and those alone, so a read of a type it
left unnamed stops with a message naming the query and the type.

```csharp
public sealed record UserFeed(Guid UserId, int Limit) : IAggregateQuery<UserPostSummary>
{
    public IEnumerable<Type> ReadTypes() => new[] { typeof(User), typeof(Post), typeof(Comment) };

    public async IAsyncEnumerable<UserPostSummary> Results(IRecall recall)
    {
        await foreach (var summary in
            (await recall.Vault<User>().Entity(UserId)).Match(
                author => Summaries(author, recall),
                _      => AsyncEnumerable.Empty<UserPostSummary>()))
            yield return summary;
    }

    private async IAsyncEnumerable<UserPostSummary> Summaries(User author, IRecall recall)
    {
        var posts = await recall.Vault<Post>().All().Where(post => post.AuthorId == UserId).ToListAsync();
        var comments = await recall.Vault<Comment>().All().ToListAsync();
        foreach (var post in posts.OrderByDescending(post => post.CreatedAt).Take(Limit))
            yield return new UserPostSummary(
                PostId: post.PostId,
                AuthorName: author.Username,
                Content: post.Content,
                LikeCount: post.LikeCount,
                CommentCount: comments.Count(comment => comment.PostId == post.PostId),
                CreatedAt: post.CreatedAt);
    }
}

await foreach (var summary in memory.Recall().Aggregate(new UserFeed(userId, 20)))
    Console.WriteLine(summary.Content);
```

An unknown author yields no entries, which is what `Match` states at the point of the read. The query
above is the one the contract suite asks on every backend, in
[`tests/Apia.Tests/Query/UserFeed.cs`](tests/Apia.Tests/Query/UserFeed.cs).

The same query text runs unchanged on Ram, on File and on Postgres.

---

## Backend overrides

When a backend can answer a query better than the generic path, the composition may supply an override.
It is chosen where the application is wired together, never in a use case, and a use case never sees its
type. A missing override is the normal case and falls through to the query's own implementation.

```csharp
public sealed class PostgresUserFeed(IDocumentStore store) : IAggregateOverride<UserFeed, UserPostSummary>
{
    // one statement, joined and grouped in the database, for the user and the limit the query names
    public IAsyncEnumerable<UserPostSummary> Results(UserFeed query, IRecall recall) => ...;
}

var memory = new PostgresMemory(
    documentStore,
    identities,
    new EmptyOverrides().With(new PostgresUserFeed(documentStore)),
    new ProcessGuard(new SemaphoreSlim(20, 20)));
```

An override is handed the query it answers, which is how it learns what was asked. A query that carries
values therefore states them as values anyone holding it can read — the record above — because a value
kept in a private field is reachable only by the query's own implementation.

The constraint tying a query to the type it returns lives on `With`, so a wiring mistake is a build
error, caught before anything ships. Asking a query no override was supplied for is not a failure: it
runs its own implementation, which is what every query does until a project has a reason to do
otherwise.

An override reads past the vault, and therefore past any scope. That is accepted and written down in
[ADR-0001](docs/adr/0001-backend-overrides-bypass-scopes.md): registering one for a query that touches
scope-protected entities is a security decision as much as a performance one.

---

## Branches

A branch is a unit of work, and the only way to write. `IBranches` hands them out, and is the whole of
what a writing use case receives.

```csharp
public interface IBranches
{
    IBranch Branch();
}

public interface IBranch
{
    IRecall Recall();
    Task Save<T>(T entity);
    Task Delete<T>(Guid id);
    Task<OneOf<Committed, Stale>> Commit();
}
```

`Recall()` hands back a read of what the branch staged, layered over what is committed — so writing and
then reading inside one unit of work returns what was just written, and any query you already have runs
inside the branch unchanged. It opens no further unit of work, so a writing use case has no read its
commit cannot protect.

```csharp
var branch = memory.Branches().Branch();
await branch.Save(post with { LikeCount = post.LikeCount + 1 });

// reads the like it just staged
await foreach (var summary in branch.Recall().Aggregate(new UserFeed(userId, 20))) { }

await branch.Commit();
```

### Stale commits

A commit reports `Stale` when the store no longer answers a read by id the way it answered it: an entity
changed underneath the branch, or an id it was told held nothing now holds one. The outcome is in the
return type, so handling it is something the compiler reminds you about:

```csharp
(await branch.Commit()).Match(
    committed => Log("saved"),
    stale     => Log(
        "someone else got there first: "
        + string.Join(", ", stale.Changes.Select(changed => $"{changed.EntityType.Name} {changed.Id}"))));
```

`Stale` carries a `Changed` per read that went stale, each naming the entity type and the id, so a
branch that read a user and a post is told about both.

Nothing is written when a commit reports `Stale`: the entity keeps the value the other branch gave it.

An id read as absent counts as read. A branch told there is no entity under an id, which then stages
one under it, goes stale when another branch got there first — so two branches creating the same entity
ends the same way as two branches editing one — the second goes stale:

```csharp
var branch = memory.Branches().Branch();

// nothing under this id yet
await branch.Recall().Vault<User>().Entity(id);
await branch.Save(new User(id, "Ada"));

// Stale, naming User id, if another branch committed a user under that id meanwhile
await branch.Commit();
```

The `Changed` this reports is the one a changed entity reports, so nothing in the outcome distinguishes
an id that gained an entity from an entity that was edited.

A read by id is what a commit compares. Streaming a type through `All` or `Matching` notes nothing, so
a branch that walked a type commits even when an entity it streamed changed, or a new one arrived in it,
meanwhile.

A commit compares what it read against what the stores hold and then writes, and the two are one step:
no other commit gets in between them. Two commits that read the same entity and write it at the very
same instant end as one `Committed` and one `Stale`, never as two `Committed`. What keeps the step
indivisible is the backend's own, and is written down with commit atomicity below.

### Commit atomicity, per backend

Every staged change is resolved to the id it will be written under before any store is touched, so an
entity that cannot be identified stops a commit before it writes anything. Beyond that, the medium
decides:

| Backend | What a commit guarantees |
|---|---|
| `Apia.Ram` | All or nothing. Applying resolved changes in process cannot fail |
| `Apia.File` | All or nothing, across entity types as well. Every type is serialised into a file beside its own, and only once all of them are written are the moves recorded and made. A commit that fails on a later type publishes none of the earlier ones, and a run interrupted between two moves is finished by the next one to open the directory |
| `Apia.Postgres` | All or nothing. A commit is one Marten transaction across every type it touches |

Each row is held to its word by a test. The contract suite asserts on every backend that a commit
carrying an entity no identity was given for stores none of what it carried, which is the resolve-first
promise above. `FileMemoryTests` asserts that a write that throws leaves the earlier entity where it was, and that a
commit failing on a later entity type leaves none of the earlier one. `PostgresBranchTests` asserts that
a commit tells the serializable session it opened to store what was staged and then saves it, which is
where the single transaction comes from.

### Racing commits, per backend

| Backend | What keeps comparing and writing one step |
|---|---|
| `Apia.Ram` | The commits of one memory take their turn, and a commit holds its turn across the comparison and the write alike |
| `Apia.File` | The same turn, held by the directory: a lock file beside the entities orders two memories over one directory, and two processes over it, as well as the branches of one memory |
| `Apia.Postgres` | A serializable transaction the commit opens for itself, holding the comparison and the write. No lock, so commits that compete for nothing never wait for each other. A refusal is asked about: a read of the branch another commit has moved makes it `Stale`, and a refusal contradicting none of its reads leaves a commit that still stands and is tried again, for up to thirty seconds. The branch's own session stays outside it, so reading through a branch holds nothing open |

`RacingCommitTests` drives the race on every backend: branches released together, over enough rounds
that a backend letting two commits through, or refusing one that contradicts nothing, cannot stay green
by luck. Commits that compete for nothing are a case of their own there, because serializable isolation
refuses them and in-process turns do not — [ADR-0010](docs/adr/0010-a-refusal-is-asked-about.md)
is what they end as. `FileMemoryTests` drives the race across two memories over one directory, which is
the case only this backend can have.

Reads take the turn too, on `Apia.Ram` and `Apia.File` alike, so a read waits for a running commit and
never answers from half of one — finding one entity type already changed while another is not. On
`Apia.Postgres` the commit's transaction gives a reader the same. `CommitVisibilityTests` holds all
three to it, with a reader running beside a commit over two entity types.

What a commit reads without writing it is covered too, on every backend: the comparison reads it inside
the same step as the write, so a commit that reads one entity to decide and writes another is held to
what it read. So is a removal. Why the mechanism differs per backend, and what was measured on Marten
before settling on it, is [ADR-0009](docs/adr/0009-the-one-commit-step-is-the-mediums-own.md).

Commits of one `Apia.Ram` or `Apia.File` memory take the turn whatever entity types they touch, so two
commits competing for nothing still wait for each other. `Apia.Postgres` has them wait for nothing.

---

## Scopes

A scope decides what is visible, writable and deletable for one filter value — the id of the signed-in
user, say. Every scope states all three rules: "anything you can see, you can change" is a decision
someone made and wrote out.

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
    memory, new EmptyOverrides(), new EmptyScopes<Guid>().With(new ConditionedAuthorScope()), signedInUserId);
```

A query's own implementation reads through the vault, so the scope holds inside it. `Condition` lets a
backend push the rule into its own query language, so the medium does the filtering. Where a rule
cannot be stated as an expression, `Condition` answers `None` and the filtering happens
in process. The test project holds the author rule both ways: the class above, in
[`ConditionedAuthorScope`](tests/Apia.Tests/Scoping/ConditionedAuthorScope.cs), and
[`AuthorScope`](tests/Apia.Tests/Scoping/AuthorScope.cs), which states the same three rules and answers
`None`. The contract suite asks each of them.

An id outside the scope reads as `NotFound`, indistinguishable from a genuine miss.

A branch from a scoped memory's write entry refuses what the scope does not permit: a save of an entity
`CanWrite` denies, and a removal of an entity `CanDelete` denies, each throwing
`UnauthorizedAccessException` at the moment it is staged. A removal reads the
entity it is about to remove without the scope, because an entity the scope hides is exactly the one a
removal must not reach.

A scoped memory carries the rule on both sides, a scoped read and a scoped write entry, so neither has
a way around the other.

`ScopeMemory` is not a complete boundary: a backend override reads past it. See
[ADR-0001](docs/adr/0001-backend-overrides-bypass-scopes.md).

---

## Backends

| Backend | When to use |
|---|---|
| `Apia.Ram` | Tests, prototypes, single-process state |
| `Apia.File` | Small apps, CLIs, dev environments, offline tools |
| `Apia.Postgres` | Production, multi-instance deployments, relational queries |

Marten decides for itself which member of an entity carries its id, so a document store handed to
`PostgresMemory` must be configured to agree with the identities. Apia does not configure Marten.

---

## Testing

Every use case can be exercised against `RamMemory`: no mocks, no containers, no network. Whatever takes
the memory in production — a use case, an endpoint, a command — takes `RamMemory` in a test:

```csharp
[Fact]
public async Task PostAppearsInFeed()
{
    var memory = new RamMemory(
        new EmptyIdentities().With(new UserId()).With(new PostId()).With(new CommentId()),
        new EmptyOverrides());
    var user = new User(Guid.NewGuid(), "alice");
    var branch = memory.Branches().Branch();
    await branch.Save(user);
    await branch.Save(new Post(Guid.NewGuid(), user.UserId, "Hello, world", LikeCount: 0, DateTime.UtcNow));
    await branch.Commit();

    Assert.Single(await memory.Recall().Aggregate(new UserFeed(user.UserId, 10)).ToListAsync());
}
```

The library's own suite works the same way: one contract suite runs through both sides of a memory
against every backend, writing only through the write entry, so a backend that does not actually write
cannot be green. A backend this machine cannot reach is reported as skipped by name, so a green local
run cannot be mistaken for full coverage. Set
`APIA_POSTGRES_CONNECTION` to include Postgres; CI sets it against a Postgres service.

Every promise this readme makes is one the suite keeps. The reads, the queries, the overrides, the
branch overlay, the stale outcome and what a scope makes visible are asked on Ram, on File and on
Postgres in [`tests/Apia.Tests/Contract/MemoryTests.cs`](tests/Apia.Tests/Contract/MemoryTests.cs); what
a scope refuses to write or to remove is held in
[`tests/Apia.Tests/Scope/ScopeTests.cs`](tests/Apia.Tests/Scope/ScopeTests.cs).

---

## Vocabulary

The word for the thing that is stored is **entity**. The full glossary — memory, recall, vault, store,
branch, commit, stale, aggregate, projection, override, scope, filter — lives in
[CONTEXT.md](CONTEXT.md).

---

## Installation

The projects are consumed from source. No package is published.

---

## License

MIT. See [LICENSE](LICENSE).
