using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>Warps checked against their queries' own implementations: a warped question fails when the answers differ or the query opens entities its warp leaves out.</summary>
public sealed class AnswerVerifyingWarpsTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_AreTheWarps_WhenTheWarpAnswersAsItsQueryDoes(IFreshMemories memories)
    {
        var createdAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var author = new User(Guid.NewGuid(), "Ada");
        var post = new Post(Guid.NewGuid(), author.UserId, "verified", 3, createdAt);
        var memory = memories.Memory(
            new AnswerVerifyingWarps(
                new EmptyWarps()
                    .With(new ConditionedUserFeedWarp())
            )
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Save(author);
        await branch.Save(post);
        await branch.Save(
            new Comment(Guid.NewGuid(), post.PostId, author.UserId, "and commented", createdAt)
        );
        await branch.Commit();

        Assert.Equal(
            new UserPostSummary(post.PostId, author.Username, post.Content, post.LikeCount, 1, createdAt),
            (
                await memory.Aggregate(
                    new UserFeedQuery(author.UserId, 1)
                )
                    .ToListAsync()
            )
                .Single()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_Result_IsTheWarps_WhenTheWarpAnswersAsItsQueryDoes(IFreshMemories memories)
    {
        var author = Guid.NewGuid();
        var memory = memories.Memory(
            new AnswerVerifyingWarps(
                new EmptyWarps()
                    .With(new ConditionedPostCountWarp())
            )
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "counted", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), author, "counted too", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            2,
            await memory.Projection(
                new PostCountQuery(author)
            )
        );
    }

    [Fact]
    public async Task Aggregate_Results_AreTheWarps_WhenTheWarpAnswersInAnotherOrder()
    {
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(
                new AnswerVerifyingWarps(
                    new EmptyWarps()
                        .With(new ReversedAllPostsWarp())
                ),
                new ExampleBlueprint()
            )
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UtcNow)
        );
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "second", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            2,
            (
                await memory.Aggregate(new AllPostsQuery())
                    .ToListAsync()
            ).Count
        );
    }

    [Fact]
    public async Task Aggregate_Results_Fail_WhenTheWarpAnswersOtherwise() => await
        Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await new DeterminismVerifyingMemory(
                    new RamMemory(
                        new AnswerVerifyingWarps(
                            new EmptyWarps()
                                .With(new BlankUserFeedWarp())
                        ),
                        new ExampleBlueprint()
                    )
                )
                    .Aggregate(
                        new UserFeedQuery(Guid.NewGuid(), 3)
                    )
                    .ToListAsync()
        );

    [Fact]
    public async Task Projection_Result_Fails_WhenTheWarpAnswersOtherwise() => await
        Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await new DeterminismVerifyingMemory(
                    new RamMemory(
                        new AnswerVerifyingWarps(
                            new EmptyWarps()
                                .With(
                                    new GivenPostCountWarp(41)
                                )
                        ),
                        new ExampleBlueprint()
                    )
                )
                    .Projection(
                        new PostCountQuery(Guid.NewGuid())
                    )
        );

    [Fact]
    public async Task Projection_Result_FailsNamingTheQuery_WhenTheWarpAnswersOtherwise() =>
        Assert.Equal(
            "The warp of PostCountQuery answers 41 where PostCountQuery itself answers 0.",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(
                    async () =>
                        await new DeterminismVerifyingMemory(
                            new RamMemory(
                                new AnswerVerifyingWarps(
                                    new EmptyWarps()
                                        .With(
                                            new GivenPostCountWarp(41)
                                        )
                                ),
                                new ExampleBlueprint()
                            )
                        )
                            .Projection(
                                new PostCountQuery(Guid.NewGuid())
                            )
                )
            ).Message
        );

    [Fact]
    public async Task Projection_Result_FailsNamingTheEntityTheWarpLeavesOut() =>
        Assert.Equal(
            "The warp of PostCountQuery bypasses a scope of Apia.Tests.Entities.Post, which PostCountQuery reads. Have " +
            "its Bypasses() answer true for every scope of what its own statement reads.",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(
                    async () =>
                        await new DeterminismVerifyingMemory(
                            new RamMemory(
                                new AnswerVerifyingWarps(
                                    new EmptyWarps()
                                        .With(new LeakingPostCountWarp())
                                ),
                                new ExampleBlueprint()
                            )
                        )
                            .Projection(
                                new PostCountQuery(Guid.NewGuid())
                            )
                )
            ).Message
        );

    [Fact]
    public async Task Projection_Result_FailsNamingTheEntityOfTheQueryItsQueryAsks_WhenTheWarpLeavesItOut() =>
        Assert.Equal(
            "The warp of PostAndMeasurementCountQuery bypasses a scope of Apia.Tests.Entities.Measurement, which " +
            "PostAndMeasurementCountQuery reads. Have its Bypasses() answer true for every scope of what its own statement reads.",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(
                    async () =>
                        await new DeterminismVerifyingMemory(
                            new RamMemory(
                                new AnswerVerifyingWarps(
                                    new EmptyWarps()
                                        .With(new LeakingPostAndMeasurementCountWarp())
                                ),
                                new ExampleBlueprint()
                            )
                        )
                            .Projection(new PostAndMeasurementCountQuery())
                )
            ).Message
        );

    [Fact]
    public void Results_AreNone_WhenNoWarpWasGiven() =>
        Assert.True(
            new AnswerVerifyingWarps(new EmptyWarps())
                .Results(
                    new AllPostsQuery(),
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    )
                        .Recall(),
                    new AlwaysTrue<Post>()
                )
                .Match(_ => false, none => true)
        );

    [Fact]
    public void Result_IsNone_WhenNoWarpWasGiven() =>
        Assert.True(
            new AnswerVerifyingWarps(new EmptyWarps())
                .Result(
                    new PostCountQuery(Guid.NewGuid()),
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    )
                        .Recall()
                )
                .Match(_ => false, none => true)
        );

    [Fact]
    public async Task Aggregate_Results_Fail_WhenTheWarpAnswersOtherwiseWithinScopes() => await
        Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await new ScopedMemory(
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    ),
                    new AnswerVerifyingWarps(
                        new EmptyWarps()
                            .With(new BlankUserFeedWarp())
                    ),
                    new EmptyScopes()
                )
                    .Aggregate(
                        new UserFeedQuery(Guid.NewGuid(), 3)
                    )
                    .ToListAsync()
        );

    [Fact]
    public void Bypasses_IsTrue_WhenTheScopesCoverWhatTheProjectionsWarpReads() =>
        Assert.True(
            new AnswerVerifyingWarps(
                new EmptyWarps()
                    .With(
                        new GivenPostCountWarp(0)
                    )
            )
                .Bypasses(
                    new PostCountQuery(Guid.NewGuid()),
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
        );

    [Fact]
    public void Bypasses_IsTrue_WhenTheScopesCoverWhatTheAggregatesWarpReads() =>
        Assert.True(
            new AnswerVerifyingWarps(
                new EmptyWarps()
                    .With(new BlankUserFeedWarp())
            )
                .Bypasses(
                    new UserFeedQuery(Guid.NewGuid(), 3),
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
        );

    [Fact]
    public async Task Projection_Result_IsTheWarps_WhenTheWarpDeniesEveryScopeOfWhatItsQueryReads() =>
        Assert.Equal(
            0,
            await new DeterminismVerifyingMemory(
                new RamMemory(
                    new AnswerVerifyingWarps(
                        new EmptyWarps()
                            .With(
                                new GivenPostCountWarp(0)
                            )
                    ),
                    new ExampleBlueprint()
                )
            )
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Results_PassTheCheck_WhenTheScopeFiltersWhatTheWarpReadsPastIt(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                reader,
                "mine",
                0,
                DateTime.UnixEpoch.AddDays(1)
            )
        );
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "someone else's",
                0,
                DateTime.UnixEpoch.AddDays(2)
            )
        );
        await branch.Commit();

        Assert.Equal(
            new[] { "mine" },
            await new ScopedMemory(
                memory,
                new AnswerVerifyingWarps(
                    new EmptyWarps()
                        .With(
                            new LimitFirstLatestPostsWarp(memory)
                        )
                ),
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(reader)
                    )
            )
                .Aggregate(
                    new LatestPostsQuery(10)
                )
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Throws_WhenTheWarpLimitsBeforeTheScopeNarrows(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                reader,
                "mine",
                0,
                DateTime.UnixEpoch.AddDays(1)
            )
        );
        await branch.Save(
            new Post(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "someone else's",
                0,
                DateTime.UnixEpoch.AddDays(2)
            )
        );
        await branch.Commit();

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await new ScopedMemory(
                memory,
                new AnswerVerifyingWarps(
                    new EmptyWarps()
                        .With(
                            new LimitFirstLatestPostsWarp(memory)
                        )
                ),
                new EmptyScopes()
                    .With(
                        new ConditionedAuthorScope(reader)
                    )
            )
                .Aggregate(
                    new LatestPostsQuery(1)
                )
                .ToListAsync()
        );
    }
}
