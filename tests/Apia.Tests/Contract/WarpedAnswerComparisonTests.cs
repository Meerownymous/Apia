using Apia.Memory;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>A commit goes stale when a warp would now answer its branch differently, on every backend.</summary>
public sealed class WarpedAnswerComparisonTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheQuery_WhenTheAnswerOfAProjectionsWarpChanged(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new StoreWidePostCountWarp(memory)
                ),
            memory
        )
            .Branches()
            .Branch();
        await askingBranch.Projection(
            new PostCountQuery(author)
        );
        var meddlingBranch = memory.Branches()
            .Branch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.Equal(
            new[] { new ChangedAnswer($"{new PostCountQuery(author)}") },
            await askingBranch.Commit()
                .Match(
                    _ => Array.Empty<ChangedAnswer>(),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheQuery_WhenTheAnswerOfAnAggregatesWarpChanged(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var askingBranch = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new StoreWideAllPostsWarp(memory)
                ),
            memory
        )
            .Branches()
            .Branch();
        await askingBranch.Aggregate(new AllPostsQuery())
            .ToListAsync();
        var meddlingBranch = memory.Branches()
            .Branch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "a thought", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(Guid.NewGuid(), "Ada")
        );

        Assert.Equal(
            new[] { new ChangedAnswer($"{new AllPostsQuery()}") },
            await askingBranch.Commit()
                .Match(
                    _ => Array.Empty<ChangedAnswer>(),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStaleNamingTheQuery_WhenTheAnswerOfAWarpThatReadsItsRecallChanged(IFreshMemories memories)
    {
        var memory = memories.Memory(
            new EmptyWarps()
                .With(new ConditionedPostCountWarp())
        );
        var author = Guid.NewGuid();
        var askingBranch = memory.Branches()
            .Branch();
        await askingBranch.Projection(
            new PostCountQuery(author)
        );
        var meddlingBranch = memory.Branches()
            .Branch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.Equal(
            new[] { new ChangedAnswer($"{new PostCountQuery(author)}") },
            await askingBranch.Commit()
                .Match(
                    _ => Array.Empty<ChangedAnswer>(),
                    stale => stale.Answers
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenTheAnswerOfAWarpChangedWithinTheScope(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = new ScopedMemory(
            memory,
            new EmptyWarps()
                .With(
                    new StoreWideAllPostsWarp(memory)
                ),
            new EmptyScopes()
                .With(
                    new ConditionedAuthorScope(author)
                )
                // The branch saves a user as well.
                .With(
                    new UnrestrictedScope<User>()
                )
        )
            .Branches()
            .Branch();
        await askingBranch.Aggregate(new AllPostsQuery())
            .ToListAsync();
        var meddlingBranch = memory.Branches()
            .Branch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.IsType<Stale>(
            (await askingBranch.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAnotherBranchWroteOutsideTheScope(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = new ScopedMemory(
            memory,
            new EmptyWarps()
                .With(
                    new StoreWideAllPostsWarp(memory)
                ),
            new EmptyScopes()
                .With(
                    new ConditionedAuthorScope(author)
                )
                // The branch saves a user as well.
                .With(
                    new UnrestrictedScope<User>()
                )
        )
            .Branches()
            .Branch();
        await askingBranch.Aggregate(new AllPostsQuery())
            .ToListAsync();
        var meddlingBranch = memory.Branches()
            .Branch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.IsType<Committed>(
            (await askingBranch.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAnotherBranchsWriteLeftTheAnswerOfAWarpAsItWas(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new StoreWidePostCountWarp(memory)
                ),
            memory
        )
            .Branches()
            .Branch();
        await askingBranch.Projection(
            new PostCountQuery(author)
        );
        var otherBranch = memory.Branches()
            .Branch();
        await otherBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await otherBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.IsType<Committed>(
            (await askingBranch.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenTheBranchStagedAnEntityItsWarpCounts(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new StoreWidePostCountWarp(memory)
                ),
            memory
        )
            .Branches()
            .Branch();
        await askingBranch.Projection(
            new PostCountQuery(author)
        );
        var otherBranch = memory.Branches()
            .Branch();
        await otherBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await otherBranch.Commit();
        await askingBranch.Save(
            new Post(Guid.NewGuid(), author, "counted from now on", 0, DateTime.UtcNow)
        );

        Assert.IsType<Committed>(
            (await askingBranch.Commit())
                .Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsCommitted_WhenAWarpAnsweredWithResultsThatAreNoEntities(IFreshMemories memories)
    {
        var user = new User(Guid.NewGuid(), "Ada");
        var askingBranch = memories.Memory(
            new EmptyWarps()
                .With(new BlankUserFeedWarp())
        )
            .Branches()
            .Branch();
        await askingBranch
            .Aggregate(
                new UserFeedQuery(user.UserId, 3)
            )
            .ToListAsync();
        await askingBranch.Save(user);

        Assert.IsType<Committed>(
            (await askingBranch.Commit())
                .Value
        );
    }
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Commit_ReportsStale_WhenTheAnswerOfAWarpChangedAfterARemovalUnderAnIdOfAllZeroes(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var author = Guid.NewGuid();
        var askingBranch = new WarpedMemory(
            new EmptyWarps()
                .With(
                    new StoreWidePostCountWarp(memory)
                ),
            memory
        )
            .Branches()
            .Branch();
        await askingBranch.Delete<Post>(Guid.Empty);
        await askingBranch.Projection(
            new PostCountQuery(author)
        );
        var meddlingBranch = memory.Branches()
            .Branch();
        await meddlingBranch.Save(
            new Post(Guid.NewGuid(), author, "a thought", 0, DateTime.UtcNow)
        );
        await meddlingBranch.Commit();
        await askingBranch.Save(
            new User(author, "Ada")
        );

        Assert.IsType<Stale>(
            (await askingBranch.Commit())
                .Value
        );
    }
}
