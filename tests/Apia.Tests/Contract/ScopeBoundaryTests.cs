using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>A scoped memory is a complete boundary on every backend: a query answers the same with and without a warp.</summary>
public sealed class ScopeBoundaryTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutAWarp_BehindAScopeStatingACondition(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            await memory.Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, author)
                    )
            ).Aggregate(new AllPostsQuery())
                .Select(post => post.Content)
                .ToListAsync(),
            await new ScopedMemory(
                memory,
                new EmptyWarps()
                    .With(
                        new MemoryWideAllPostsWarp(memory)
                    ),
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, author)
                    )
            ).Aggregate(new AllPostsQuery())
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_LeaveOutEveryEntityTheScopeExcludes_WhenTheWarpAnswersWithOne(
        IFreshMemories memories
    ) =>
        Assert.Empty(
            await new ScopedMemory(
                memories.Memory(new EmptyWarps()),
                new EmptyWarps()
                    .With(
                        new GivenAllPostsWarp(
                            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                        )
                    ),
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, Guid.NewGuid())
                    )
            ).Aggregate(new AllPostsQuery())
                .ToListAsync()
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutAWarp_WhenTheWarpReadsAScopedEntityItDoesNotReturn(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var stranger = new User(Guid.NewGuid(), "Ralph");
        var branch = memory.NewBranch();
        await branch.Save(stranger);
        await branch.Save(
            new Post(Guid.NewGuid(), stranger.UserId, "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            await memory.Scoped(
                new EmptyScopes()
                    .With(
                        new AuthorScope(reader)
                    )
            ).Aggregate(
                new UserFeedQuery(stranger.UserId, 20)
            ).CountAsync(),
            await new ScopedMemory(
                memory,
                new EmptyWarps()
                    .With(new BlankUserFeedWarp()),
                new EmptyScopes()
                    .With(
                        new AuthorScope(reader)
                    )
            ).Aggregate(
                new UserFeedQuery(stranger.UserId, 20)
            ).CountAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_Result_IsTheSame_WithAndWithoutAWarp_WhenTheWarpReadsAScopedEntity(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.Save(
            new Post(Guid.NewGuid(), stranger, "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), reader, "mine", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            await memory.Scoped(
                new EmptyScopes()
                    .With(
                        new AuthorScope(reader)
                    )
            ).Recall()
                .Projection(
                    new PostCountQuery(stranger)
                ),
            await new ScopedMemory(
                memory,
                new EmptyWarps()
                    .With(
                        new GivenPostCountWarp(41)
                    ),
                new EmptyScopes()
                    .With(
                        new AuthorScope(reader)
                    )
            ).Recall()
                .Projection(
                    new PostCountQuery(stranger)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_Result_ComesFromTheWarp_WhenTheWarpReadsNoScopedEntity(IFreshMemories memories) =>
        Assert.Equal(
            41,
            await new ScopedMemory(
                memories.Memory(new EmptyWarps()),
                new EmptyWarps()
                    .With(
                        new GivenMeasurementCountWarp(41)
                    ),
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            ).Recall()
                .Projection(new MeasurementCountQuery())
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_LeaveOutEveryEntityTheScopeExcludes_WhenTheWarpOfTheMemoryInsideAnswersWithOne(
        IFreshMemories memories
    ) =>
        Assert.Empty(
            await memories.Memory(
                new EmptyWarps()
                    .With(
                        new GivenAllPostsWarp(
                            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UnixEpoch)
                        )
                    )
            ).Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, Guid.NewGuid())
                    )
            ).Aggregate(new AllPostsQuery())
                .ToListAsync()
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Recall_LeavesOutEveryEntityTheScopeExcludes_WhenTheWarpAnswersWithOne(
        IFreshMemories memories
    ) =>
        Assert.Empty(
            await new ScopedMemory(
                memories.Memory(new EmptyWarps()),
                new EmptyWarps()
                    .With(
                        new GivenAllPostsWarp(
                            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                        )
                    ),
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, Guid.NewGuid())
                    )
            ).NewBranch()
                .Aggregate(new AllPostsQuery())
                .ToListAsync()
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutALimitingWarp_BehindAScopeStatingNoCondition(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                reader,
                "mine, oldest",
                0,
                DateTime.UnixEpoch.AddDays(1)
            )
        );
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                reader,
                "mine, older",
                0,
                DateTime.UnixEpoch.AddDays(2)
            )
        );
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                reader,
                "mine, latest",
                0,
                DateTime.UnixEpoch.AddDays(3)
            )
        );
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "someone else's, newer",
                0,
                DateTime.UnixEpoch.AddDays(4)
            )
        );
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "someone else's, newest",
                0,
                DateTime.UnixEpoch.AddDays(5)
            )
        );
        await branch.Commit();

        Assert.Equal(
            await memory.Scoped(
                new EmptyScopes()
                    .With(
                        new AuthorScope(reader)
                    )
            ).Aggregate(
                new LatestPostsQuery(2)
            ).Select(post => post.Content)
                .ToListAsync(),
            await new ScopedMemory(
                memory,
                new EmptyWarps()
                    .With(
                        new LimitFirstLatestPostsWarp(memory)
                    ),
                new EmptyScopes()
                    .With(
                        new AuthorScope(reader)
                    )
            ).Aggregate(
                new LatestPostsQuery(2)
            ).Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutALimitingWarp_BehindAScopeStatingACondition(
        IFreshMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                reader,
                "mine, oldest",
                0,
                DateTime.UnixEpoch.AddDays(1)
            )
        );
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                reader,
                "mine, older",
                0,
                DateTime.UnixEpoch.AddDays(2)
            )
        );
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                reader,
                "mine, latest",
                0,
                DateTime.UnixEpoch.AddDays(3)
            )
        );
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "someone else's, newer",
                0,
                DateTime.UnixEpoch.AddDays(4)
            )
        );
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "someone else's, newest",
                0,
                DateTime.UnixEpoch.AddDays(5)
            )
        );
        await branch.Commit();

        Assert.Equal(
            await memory.Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, reader)
                    )
            ).Aggregate(
                new LatestPostsQuery(2)
            ).Select(post => post.Content)
                .ToListAsync(),
            await new ScopedMemory(
                memory,
                new EmptyWarps()
                    .With(
                        new NarrowFirstLatestPostsWarp(memory)
                    ),
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, reader)
                    )
            ).Aggregate(
                new LatestPostsQuery(2)
            ).Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Save_Throws_WhereItReplacesAnEntityTheScopeForbids(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow);
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await memory.Scoped(
                new EmptyScopes()
                    .With(
                        new AuthorScope(author)
                    )
            ).NewBranch()
                .Save(post with { AuthorId = author })
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Commit_IsStale_WhereTheEntityASaveReplacesChangedMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var post = new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow);
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var branch =
            memory.Scoped(
                new EmptyScopes()
                    .With(
                        new AuthorScope(author)
                    )
            ).NewBranch();
        await branch.Save(post with { Content = "mine, rewritten" });
        var meddlingBranch = memory.NewBranch();
        await meddlingBranch.Save(post with { AuthorId = Guid.NewGuid() });
        await meddlingBranch.Commit();

        Assert.False(
            await branch.Commit()
                .Match(committed => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Save_Throws_WhereItReplacesABlobTheScopeForbids(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var owner = Guid.NewGuid();
        var scan = new Scan(Guid.NewGuid(), Guid.NewGuid());
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save<IBlob<Scan>>(
            new AsBlob<Scan>(
                scan,
                new GivenContent(
                    new MemoryStream([1, 2])
                )
            )
        );
        await seedingBranch.Commit();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await memory.Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Scan>(scan => scan.OwnerId, owner)
                    )
            ).NewBranch()
                .Save<IBlob<Scan>>(
                    new AsBlob<Scan>(
                        scan with { OwnerId = owner },
                        new GivenContent(
                            new MemoryStream([3, 4])
                        )
                    )
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Save_Throws_WhereNoScopeCoversTheEntity(IFreshMemories memories) => await
        Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await memories.Memory(new EmptyWarps())
                .Scoped(
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                ).NewBranch()
                .Save(
                    new User(Guid.NewGuid(), "uncovered")
                )
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Delete_Throws_WhereNoScopeCoversTheEntity(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "uncovered");
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await memory.Scoped(
                new EmptyScopes()
            ).NewBranch()
                .Delete<User>(user.UserId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Entity_IsTheStoredOne_WhereNoScopeCoversIt(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "uncovered");
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();

        Assert.Equal(
            user,
            await memory.Scoped(
                new EmptyScopes()
            ).Entities<User>()
                .Entity(user.UserId)
                .Match(stored => stored, _ => new User(Guid.Empty, "missing"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Save_Commits_WhereAnUnrestrictedScopeCoversTheEntity(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "everyone's");
        var branch = memory.Scoped(
            new EmptyScopes()
                .With(
                    new UnrestrictedScope<User>()
                )
        ).NewBranch();
        await branch.Save(user);
        await branch.Commit();

        Assert.Equal(
            user,
            await memory.Entities<User>()
                .Entity(user.UserId)
                .Match(stored => stored, _ => new User(Guid.Empty, "missing"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Save_Throws_WhereNoScopeCoversTheBlob(IFreshMemories memories) => await
        Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await memories.Memory(new EmptyWarps())
                .Scoped(
                    new EmptyScopes()
                ).NewBranch()
                .Save<IBlob<Scan>>(
                    new AsBlob<Scan>(
                        new Scan(Guid.NewGuid(), Guid.NewGuid()),
                        new GivenContent(
                            new MemoryStream([1, 2])
                        )
                    )
                )
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_AreTheWarpAnswerWithinTheScope_WhenAMemoryBuiltFromARunningBranchIsScoped(
        IFreshMemories memories
    )
    {
        var reader = Guid.NewGuid();
        Assert.Equal(
            ["mine"],
            await RunningBranchMemory(
                memories.Memory(
                    new EmptyWarps()
                        .With(
                            new GivenAllPostsWarp(
                                new Post(Guid.NewGuid(), reader, "mine", 0, DateTime.UnixEpoch),
                                new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UnixEpoch)
                            )
                        )
                )
            ).Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, reader)
                    )
            ).Aggregate(new AllPostsQuery())
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Branch_Recall_IsTheWarpAnswerWithinTheScope_WhenTheBranchIsScoped(IFreshMemories memories)
    {
        var reader = Guid.NewGuid();
        Assert.Equal(
            ["mine"],
            await new ScopedBranch(
                memories.Memory(
                    new EmptyWarps()
                        .With(
                            new GivenAllPostsWarp(
                                new Post(Guid.NewGuid(), reader, "mine", 0, DateTime.UnixEpoch),
                                new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UnixEpoch)
                            )
                        )
                ).NewBranch(),
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, reader)
                    )
            ).Recall()
                .Aggregate(new AllPostsQuery())
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutAWarp_InAMemoryScopedTwice(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var chosen = new Post(Guid.NewGuid(), author, "mine, chosen", 0, DateTime.UtcNow);
        var branch = memory.NewBranch();
        await branch.Save(chosen);
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            await memory.Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.PostId, chosen.PostId)
                    )
            ).Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, author)
                    )
            ).Aggregate(new AllPostsQuery())
                .Select(post => post.Content)
                .ToListAsync(),
            await new ScopedMemory(
                memory,
                new EmptyWarps()
                    .With(
                        new MemoryWideAllPostsWarp(memory)
                    ),
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.PostId, chosen.PostId)
                    )
            ).Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, author)
                    )
            ).Aggregate(new AllPostsQuery())
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    /// <summary>A memory built from a running branch of the given memory, which recalls through that memory.</summary>
    private static IMemory RunningBranchMemory(IMemory memory) =>
        new AsMemory(
            memory.Recall(),
            new AsMemorizing(memory.NewBranch())
        );
}
