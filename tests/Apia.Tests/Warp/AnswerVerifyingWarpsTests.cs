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

/// <summary>Tests that a query throws if its warp gives another answer than the query itself.</summary>
// It also throws if the warp does not ask for the scope of every entity that the query reads.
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
        var branch = memory.NewBranch();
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
                ).ToListAsync()
            ).Single()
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
        var branch = memory.NewBranch();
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
            await memory.Recall()
                .Projection(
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
        var branch = memory.NewBranch();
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
                ).Aggregate(
                    new UserFeedQuery(Guid.NewGuid(), 3)
                ).ToListAsync()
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
                ).Recall()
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
                        ).Recall()
                            .Projection(
                                new PostCountQuery(Guid.NewGuid())
                            )
                )
            ).Message
        );

    [Fact]
    public async Task Projection_Result_FailsNamingTheEntityTheWarpLeavesOut() =>
        Assert.Equal(
            "The warp of PostCountQuery asks no scope of Apia.Tests.Entities.Post, which PostCountQuery reads. Have it " +
            "narrow every entity it reads past its recall by new IsInScope<T>(scopes).",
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
                        ).Recall()
                            .Projection(
                                new PostCountQuery(Guid.NewGuid())
                            )
                )
            ).Message
        );

    [Fact]
    public async Task Projection_Result_FailsNamingTheEntityOfTheQueryItsQueryAsks_WhenTheWarpLeavesItOut() =>
        Assert.Equal(
            "The warp of TotalCountQuery asks no scope of Apia.Tests.Entities.Measurement, which " +
            "TotalCountQuery reads. Have it narrow every entity it reads past its recall by new IsInScope<T>(scopes).",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(
                    async () =>
                        await new DeterminismVerifyingMemory(
                            new RamMemory(
                                new AnswerVerifyingWarps(
                                    new EmptyWarps()
                                        .With(new LeakingTotalCountWarp())
                                ),
                                new ExampleBlueprint()
                            )
                        ).Recall()
                            .Projection(new TotalCountQuery())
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
                    ).Recall(),
                    new EmptyScopes()
                ).Match(_ => false, none => true)
        );

    [Fact]
    public void Result_IsNone_WhenNoWarpWasGiven() =>
        Assert.True(
            new AnswerVerifyingWarps(new EmptyWarps())
                .Result(
                    new PostCountQuery(Guid.NewGuid()),
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    ).Recall(),
                    new EmptyScopes()
                ).Match(_ => false, none => true)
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
                ).Aggregate(
                    new UserFeedQuery(Guid.NewGuid(), 3)
                ).ToListAsync()
        );

    [Fact]
    public async Task Projection_Result_IsTheWarpAnswer_WhenTheWarpAsksTheScopeOfEverythingItsQueryReads() =>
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
            ).Recall()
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
        var branch = memory.NewBranch();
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
                            new LimitFirstPostsWarp(memory)
                        )
                ),
                new OwnerScopes<Post>(post => post.AuthorId, reader)
            ).Aggregate(
                new LatestPostsQuery(10)
            ).Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_Throws_WhenTheWarpLimitsBeforeTheScopeNarrows(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var reader = Guid.NewGuid();
        var branch = memory.NewBranch();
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
                            new LimitFirstPostsWarp(memory)
                        )
                ),
                new OwnerScopes<Post>(post => post.AuthorId, reader)
            ).Aggregate(
                new LatestPostsQuery(1)
            ).ToListAsync()
        );
    }

    [Fact]
    public async Task Projection_Result_FailsSayingWhatJsonLeavesOut_WhenOnlyAnIgnoredMemberDiffers() =>
        Assert.Contains(
            "JSON leaves out",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new RamMemory(
                        new AnswerVerifyingWarps(
                            new EmptyWarps()
                                .With(new GivenAuthorPopularityWarp(3))
                        ),
                        new ExampleBlueprint()
                    ).Recall()
                        .Projection(
                            new AuthorPopularityQuery(
                                Guid.NewGuid()
                            )
                        )
                )
            ).Message
        );

    [Fact]
    public async Task Projection_Result_IsTheWarps_WhenBothAnswersAreEqualByAnEqualityOfTheirOwn() =>
        Assert.Equal(
            3,
            (
                await new RamMemory(
                    new AnswerVerifyingWarps(
                        new EmptyWarps()
                            .With(new GivenLikeLevelWarp(3))
                    ),
                    new ExampleBlueprint()
                ).Recall()
                    .Projection(
                        new LikeLevelQuery()
                    )
            ).Likes
        );

    [Fact]
    public async Task Projection_Result_IsTheWarps_WhenAnswersThatHideAValueShowTheSame() =>
        Assert.Equal(
            1,
            (
                await new RamMemory(
                    new AnswerVerifyingWarps(
                        new EmptyWarps()
                            .With(new GivenViewedPictureWarp(1))
                    ),
                    new ExampleBlueprint()
                ).Recall()
                    .Projection(
                        new ViewedPictureQuery()
                    )
            ).Number
        );

    [Fact]
    public async Task Projection_Result_Fails_WhenAnswersThatHideAValueShowAnother() => await
        Assert.ThrowsAsync<InvalidOperationException>(() =>
            new RamMemory(
                new AnswerVerifyingWarps(
                    new EmptyWarps()
                        .With(new GivenViewedPictureWarp(2))
                ),
                new ExampleBlueprint()
            ).Recall()
                .Projection(
                    new ViewedPictureQuery()
                )
        );
}
