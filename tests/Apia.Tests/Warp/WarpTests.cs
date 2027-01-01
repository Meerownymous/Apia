using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Warp;

public sealed class WarpTests
{
    [Fact]
    public async Task Aggregate_Results_ComeFromTheWarp_WhenOneWasGiven()
    {
        var answer = new Post(Guid.NewGuid(), Guid.NewGuid(), "from the backend", 0, DateTime.UtcNow);
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(
                new GivenAllPostsWarp(answer)
                    .AsWarps(),
                new ExampleBlueprint()
            )
        );
        var branch = memory.NewBranch();
        await branch.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "from the store", 0, DateTime.UtcNow));
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            answer,
            (
                await memory.Aggregate(new AllPostsQuery())
                    .ToListAsync()
            ).Single()
        );
    }

    [Fact]
    public async Task Aggregate_Results_ComeFromTheQuery_WhenNoWarpWasGiven()
    {
        var memory = new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()));
        var stored = new Post(Guid.NewGuid(), Guid.NewGuid(), "from the store", 0, DateTime.UtcNow);
        var branch = memory.NewBranch();
        await branch.Save(stored);
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            stored,
            (
                await memory.Aggregate(new AllPostsQuery())
                    .ToListAsync()
            ).Single()
        );
    }

    [Fact]
    public async Task Aggregate_Results_AnswerTheUserAndTheLimitTheQueryNamed()
    {
        var user = Guid.NewGuid();

        Assert.Equal(
            new[] { user.ToString(), user.ToString(), user.ToString() },
            (
                await new DeterminismVerifyingMemory(
                    new RamMemory(
                        new BlankUserFeedWarp()
                            .AsWarps(),
                        new ExampleBlueprint()
                    )
                ).Aggregate(new UserFeedQuery(user, 3))
                    .ToListAsync()
            ).Select(summary => summary.AuthorName)
        );
    }

    [Fact]
    public async Task Projection_Result_ComesFromTheWarp_WhenOneWasGiven() =>
        Assert.Equal(
            41,
            await new DeterminismVerifyingMemory(
                new RamMemory(
                    new GivenPostCountWarp(41)
                        .AsWarps(),
                    new ExampleBlueprint()
                )
            ).Recall()
                .Projection(new PostCountQuery(Guid.NewGuid()))
        );

    [Fact]
    public async Task Projection_Result_ComesFromTheWarp_WhenTheScopedMemoryWasGivenOne() =>
        Assert.Equal(
            41,
            await new ScopedMemory(
                new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint())),
                new GivenMeasurementCountWarp(41)
                    .AsWarps(),
                new AuthorScopes(Guid.NewGuid())
            ).Recall()
                .Projection(new MeasurementCountQuery())
        );

    [Fact]
    public async Task Projection_Result_ComesFromTheQuery_WhenTheScopedMemoryWasGivenNoWarp() =>
        Assert.Equal(
            0,
            await new DeterminismVerifyingMemory(
                new RamMemory(
                    new GivenPostCountWarp(41)
                        .AsWarps(),
                    new ExampleBlueprint()
                )
            ).Scoped(new AuthorScopes(Guid.NewGuid()))
                .Recall()
                .Projection(new PostCountQuery(Guid.NewGuid()))
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_ComeFromTheWarpOfTheInnerMemory_BeneathAWarpedMemoryWithOtherWarps(
        IFreshMemories memories
    ) =>
        Assert.Equal(
            ["the inner warp's"],
            await new WarpedMemory(
                new GivenPostCountWarp(41)
                    .AsWarps(),
                memories.Memory(
                    new GivenAllPostsWarp(new Post(Guid.NewGuid(), Guid.NewGuid(), "the inner warp's", 0, DateTime.UnixEpoch))
                        .AsWarps()
                )
            ).Aggregate(new AllPostsQuery())
                .Select(post => post.Content)
                .ToListAsync()
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_ComeFromTheWarpOfTheInnerMemoryWithinTheScope_BeneathAScopedMemoryWithOtherWarps(
        IFreshMemories memories
    )
    {
        var reader = Guid.NewGuid();
        Assert.Equal(
            ["mine"],
            await new ScopedMemory(
                memories.Memory(
                    new GivenAllPostsWarp(
                        new Post(Guid.NewGuid(), reader, "mine", 0, DateTime.UnixEpoch),
                        new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UnixEpoch)
                    ).AsWarps()
                ),
                new GivenPostCountWarp(41)
                    .AsWarps(),
                new OwnerScopes<Post>(post => post.AuthorId, reader)
            ).Aggregate(new AllPostsQuery())
                .Select(post => post.Content)
                .ToListAsync()
        );
    }
}
