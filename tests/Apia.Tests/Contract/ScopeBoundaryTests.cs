using System.Linq.Expressions;
using Apia.Composition;
using Apia.Query;
using Apia.Scope;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>A scoped memory is a complete boundary: behind a scope a query answers the same with and without a warp, on every backend; an unreachable backend shows as skipped.</summary>
public sealed class ScopeBoundaryTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutAWarp_BehindAScopeStatingACondition(
        ITheoryMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(author)
                    )
            )
                .Aggregate(new AllPostsQuery())
                .Select(post => post.Content)
                .ToListAsync(),
            await new ScopedMemory(
                memory,
                new EmptyWarps()
                    .With(
                        new StoreWideAllPosts(memory)
                    ),
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(author)
                    )
            )
                .Aggregate(new AllPostsQuery())
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_LeaveOutEveryEntityTheScopeExcludes_WhenTheWarpAnswersWithOne(
        ITheoryMemories memories
    ) =>
        Assert.Empty(
            await new ScopedMemory(
                memories.Memory(new EmptyWarps()),
                new EmptyWarps()
                    .With(
                        new HandWrittenAllPosts(
                            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                        )
                    ),
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(Guid.NewGuid())
                    )
            )
                .Aggregate(new AllPostsQuery())
                .ToListAsync()
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutAWarp_WhenTheWarpNamesAScopedTypeItDoesNotReturn(
        ITheoryMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var stranger = new User(Guid.NewGuid(), "Ralph");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(stranger);
        await branch.Save(
            new Post(Guid.NewGuid(), stranger.UserId, "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new AuthorScope(reader)
                    )
            )
                .Aggregate(
                    new UserFeedQuery(stranger.UserId, 20)
                )
                .CountAsync(),
            await new ScopedMemory(
                memory,
                new EmptyWarps()
                    .With(new HandWrittenUserFeed()),
                new EmptyScopes()
                    .With(
                        new AuthorScope(reader)
                    )
            )
                .Aggregate(
                    new UserFeedQuery(stranger.UserId, 20)
                )
                .CountAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_IsTheSame_WithAndWithoutAWarp_WhenTheWarpNamesAScopedType(
        ITheoryMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), stranger, "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), reader, "mine", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new AuthorScope(reader)
                    )
            )
                .Projection(
                    new PostCountQuery(stranger)
                ),
            await new ScopedMemory(
                memory,
                new EmptyWarps()
                    .With(
                        new HandWrittenPostCount(41)
                    ),
                new EmptyScopes()
                    .With(
                        new AuthorScope(reader)
                    )
            )
                .Projection(
                    new PostCountQuery(stranger)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_ComesFromTheWarp_WhenTheWarpNamesNoScopedType(ITheoryMemories memories) =>
        Assert.Equal(
            41,
            await new ScopedMemory(
                memories.Memory(new EmptyWarps()),
                new EmptyWarps()
                    .With(
                        new HandWrittenMeasurementCount(41)
                    ),
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            )
                .Projection(new MeasurementCountQuery())
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Warp_IsOfferedTheScopesCondition_WhenTheScopeStatesOne(ITheoryMemories memories)
    {
        var offered = new List<Expression<Func<Post, bool>>>();
        await new ScopedMemory(
            memories.Memory(new EmptyWarps()),
            new EmptyWarps()
                .With(
                    new ConditionRecordingAllPosts(offered)
                ),
            new EmptyScopes()
                .With(
                    new ConditionedAuthorScope(Guid.NewGuid())
                )
        )
            .Aggregate(new AllPostsQuery())
            .ToListAsync();

        Assert.False(
            offered.Single()
                .Compile()(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_LeaveOutEveryEntityTheScopeExcludes_WhenTheWarpOfTheMemoryInsideAnswersWithOne(
        ITheoryMemories memories
    ) =>
        Assert.Empty(
            await new ScopedMemory(
                memories.Memory(
                    new EmptyWarps()
                        .With(
                            new HandWrittenAllPosts(
                                new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UnixEpoch)
                            )
                        )
                ),
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(Guid.NewGuid())
                    )
            )
                .Aggregate(new AllPostsQuery())
                .ToListAsync()
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Branch_Recall_LeavesOutEveryEntityTheScopeExcludes_WhenTheWarpAnswersWithOne(
        ITheoryMemories memories
    ) =>
        Assert.Empty(
            await new ScopedMemory(
                memories.Memory(new EmptyWarps()),
                new EmptyWarps()
                    .With(
                        new HandWrittenAllPosts(
                            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                        )
                    ),
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(Guid.NewGuid())
                    )
            )
                .Branches()
                .Branch()
                .Aggregate(new AllPostsQuery())
                .ToListAsync()
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutALimitingWarp_BehindAScopeStatingNoCondition(
        ITheoryMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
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
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new AuthorScope(reader)
                    )
            )
                .Aggregate(
                    new LatestPostsQuery(2)
                )
                .Select(post => post.Content)
                .ToListAsync(),
            await new ScopedMemory(
                memory,
                new EmptyWarps()
                    .With(
                        new LimitFirstLatestPosts(memory)
                    ),
                new EmptyScopes()
                    .With(
                        new AuthorScope(reader)
                    )
            )
                .Aggregate(
                    new LatestPostsQuery(2)
                )
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreTheSame_WithAndWithoutALimitingWarp_BehindAScopeStatingACondition(
        ITheoryMemories memories
    )
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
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
            await new ScopedMemory(
                memory,
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(reader)
                    )
            )
                .Aggregate(
                    new LatestPostsQuery(2)
                )
                .Select(post => post.Content)
                .ToListAsync(),
            await new ScopedMemory(
                memory,
                new EmptyWarps()
                    .With(
                        new NarrowedLatestPosts(memory)
                    ),
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(reader)
                    )
            )
                .Aggregate(
                    new LatestPostsQuery(2)
                )
                .Select(post => post.Content)
                .ToListAsync()
        );
    }
}
