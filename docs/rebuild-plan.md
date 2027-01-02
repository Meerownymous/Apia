# Rebuild plan

We agreed on this plan in the design session of 2026-09-11, and all of it is done. This file records what we decided
that day and why. Later decisions changed many of the names and shapes below. For what is true today, see GLOSSARY.md,
docs/adr/ and CLAUDE.md.

We started with a solution that did not compile. There was one `CS1961` in `src/Apia/IAggregateSource.cs`, in the core
project, so no project that depends on it could be built. Two of three backends had no tests at all. Writing to Postgres
did nothing, and nobody was told.

## Decisions

| # | Question | Decision |
|---|---|---|
| 1 | Breaking changes | Allowed. Nobody uses Apia yet, and no package is published |
| 2 | Untyped `object query` | A query has a result type and its own implementation, which works with any storage. Warps for a backend are optional, and we register them where we compose the memory. See ADR-0002 |
| 3 | Scope versus warp | A scope also applies to warps, and a scoped memory is a complete boundary. See ADR-0049 and issue #12 |
| 4 | Reading inside a branch | `IBranch.Memory()` returns a memory whose entities show the staged changes on top of the committed state |
| 5 | Commit atomicity | Each backend commits as atomically as its medium allows, and we write down the limits |
| 6 | Concurrent branches | Optimistic. Stores have versions, `Commit` returns `OneOf<Committed, Stale>`, `Conflict<T>` is replaced |
| 7 | Behaviourless value carriers | Allowed as `record` / `record struct`. We changed the rule |
| 8 | Verb-named accessors | `Build` → `Memory`, `Load`/`Get` → `Entity`, `AsLinq` → `Condition`. Bool methods state a fact and keep their verbs |
| 9 | The stored thing | **Entity**. We no longer use the word `record`, and `PostRecord` becomes `Post`. See GLOSSARY.md |
| 10 | Default interface implementations | Forbidden. Every scope defines its own write and delete policy |
| 11 | The memory map | Removed. A memory is constructed from `EmptyIdentities` and `EmptyOverrides`. Both are fluent, with extension methods that add decorators. See ADR-0033 |
| 12 | Tonga | We only follow its style and don't depend on it. Meerownymous/Tonga#52 tracks what it lacks for async |
| 13 | Backend coverage | One contract suite runs on all three backends, with Postgres in CI. A faked `IDocumentSession` protects us right away |
| 14 | Dead code | There are three scope mechanisms, and only one is in use. We delete the other two, along with `Conflict.cs`. We mark the blog article as outdated now and rewrite it after the rebuild |
| 15 | Landing | Four pull requests, below |

## Target shape

```csharp
public interface IMemory
{
    IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query);
    Task<T>             Projection<T>(IProjectionQuery<T> query);
    IEntities<T>        Entities<T>();
    IBranch             Branch();
}

public interface IEntities<T>
{
    Task<OneOf<T, NotFound>> Entity(Guid id);
    IAsyncEnumerable<T>      All();
    IAsyncEnumerable<T>      Matching(Expression<Func<T, bool>> predicate);
}

public interface IBranch
{
    IMemory Memory();
    Task Save<T>(T entity);
    Task Delete<T>(Guid id);
    Task<OneOf<Committed, Stale>> Commit();
}

public interface IAggregateQuery<T>  { IAsyncEnumerable<T> Results(IMemory memory); }
public interface IProjectionQuery<T> { Task<T> Result(IMemory memory); }
```

This is how we compose a memory, with the same identities on every backend:

```csharp
var identities = new EmptyIdentities().With(new UserId()).With(new PostId()).With(new CommentId());

var ram = new RamMemory(identities, new EmptyOverrides());
var pg  = new PostgresMemory(documentStore, identities, new EmptyOverrides().With(new PostgresUserFeed(documentStore)));
```

## Landed

All four steps below are in the source code.

### 1. Heal and clear out — landed

In this step we mostly removed things:

- We removed the variance error, so the solution builds.
- `FileStore` used to truncate a file and then write it. Now it writes a pending file and renames it.
- We deleted `src/Apia.Scoped/`, the parallel policy mechanism and `Conflict.cs`.
- We removed dead `<see cref>` tags and switched on documentation generation, so they cannot come back.
- We corrected the readme and marked the blog article as outdated.

### 2. Core and Ram — landed

This step added:

- `IAggregateQuery<T>` / `IProjectionQuery<T>`
- `IIdentities` and `IOverrides` as decorators with fluent extension methods
- `StagedEntities`, so a branch reads its own writes
- versions in every store, and `Stale` on commit
- `IScope` with `Condition` and no default implementations
- the entity vocabulary
- the contract suite as a `[SkippableTheory]` over a `ClassData` backend provider

We deviated from the plan above in one point, the rollback on Ram. We resolve every staged change to its id before we
write to the first store. After that, applying the changes in process cannot fail. So the snapshot from the plan had
nothing left to protect.

### 3. File — landed

This backend is now just `FileStore`, `FileStores` and `FileMemory`. A commit writes once per type, and the rename makes
that write atomic for each type. This medium can't make a commit atomic across types, and the documentation of
`FileMemory` says so. The backend is now part of the contract suite.

### 4. Postgres — landed

We rewrote this backend on top of the Marten session. `PostgresStore` writes into the session and `PostgresBranch` saves
it, so a commit is one transaction.

The bug that shipped was a call that was built into a value and never invoked. A substituted `IDocumentSession` protects
us from this kind of bug without Docker. The contract tests for Postgres run wherever `APIA_POSTGRES_CONNECTION` is set.
Everywhere else, they are reported as skipped, by name.
