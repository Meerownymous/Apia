using Apia.Composition;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Ram;
using Apia.Scope;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>Warps checked against their queries' own implementations: a warped question fails when the answers differ or the query opens a type its warp leaves out.</summary>
public sealed class VerifiedWarpsTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_AreTheWarps_WhenTheWarpAnswersAsItsQueryDoes(ITheoryMemories memories)
    {
        var written = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var author = new User(Guid.NewGuid(), "Ada");
        var post = new Post(Guid.NewGuid(), author.UserId, "verified", 3, written);
        var memory = memories.Memory(
            new VerifiedWarps(
                new EmptyWarps()
                    .With(new ConditionedUserFeed())
            )
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Save(author);
        await branch.Save(post);
        await branch.Save(
            new Comment(Guid.NewGuid(), post.PostId, author.UserId, "and commented", written)
        );
        await branch.Commit();

        Assert.Equal(
            new UserPostSummary(post.PostId, author.Username, post.Content, post.LikeCount, 1, written),
            (
                await memory.Aggregate(
                    new UserFeed(author.UserId, 1)
                )
                    .ToListAsync()
            )
                .Single()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Projection_Result_IsTheWarps_WhenTheWarpAnswersAsItsQueryDoes(ITheoryMemories memories)
    {
        var author = Guid.NewGuid();
        var memory = memories.Memory(
            new VerifiedWarps(
                new EmptyWarps()
                    .With(new ConditionedPostCount())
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
                new PostCount(author)
            )
        );
    }

    [Fact]
    public async Task Aggregate_Results_AreTheWarps_WhenTheWarpAnswersInAnotherOrder()
    {
        var memory = new RamMemory(
            new ExampleIdentities(),
            new VerifiedWarps(
                new EmptyWarps()
                    .With(new ReversedAllPosts())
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
                await memory.Aggregate(new AllPosts())
                    .ToListAsync()
            ).Count
        );
    }

    [Fact]
    public async Task Aggregate_Results_Fail_WhenTheWarpAnswersOtherwise() => await
        Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await new RamMemory(
                    new ExampleIdentities(),
                    new VerifiedWarps(
                        new EmptyWarps()
                            .With(new HandWrittenUserFeed())
                    )
                )
                    .Aggregate(
                        new UserFeed(Guid.NewGuid(), 3)
                    )
                    .ToListAsync()
        );

    [Fact]
    public async Task Projection_Result_Fails_WhenTheWarpAnswersOtherwise() => await
        Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await new RamMemory(
                    new ExampleIdentities(),
                    new VerifiedWarps(
                        new EmptyWarps()
                            .With(
                                new HandWrittenPostCount(41)
                            )
                    )
                )
                    .Projection(
                        new PostCount(Guid.NewGuid())
                    )
        );

    [Fact]
    public async Task Projection_Result_FailsNamingTheQuery_WhenTheWarpAnswersOtherwise() =>
        Assert.Equal(
            "The warp of PostCount answers 41 where PostCount itself answers 0.",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(
                    async () =>
                        await new RamMemory(
                            new ExampleIdentities(),
                            new VerifiedWarps(
                                new EmptyWarps()
                                    .With(
                                        new HandWrittenPostCount(41)
                                    )
                            )
                        )
                            .Projection(
                                new PostCount(Guid.NewGuid())
                            )
                )
            ).Message
        );

    [Fact]
    public async Task Projection_Result_FailsNamingTheTypeTheWarpLeavesOut() =>
        Assert.Equal(
            "PostCount reads Post, which its warp leaves out. Name typeof(Post) in the ReadTypes() of " +
            "the warp of PostCount, which lists every entity type the warp's own statement reads.",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(
                    async () =>
                        await new RamMemory(
                            new ExampleIdentities(),
                            new VerifiedWarps(
                                new EmptyWarps()
                                    .With(new UnlistedPostCount())
                            )
                        )
                            .Projection(
                                new PostCount(Guid.NewGuid())
                            )
                )
            ).Message
        );

    [Fact]
    public async Task Projection_Result_FailsNamingTheTypeOfTheQueryItsQueryAsks_WhenTheWarpLeavesItOut() =>
        Assert.Equal(
            "AskedMeasurementCount reads Measurement, which its warp leaves out. Name typeof(Measurement) in " +
            "the ReadTypes() of the warp of AskedMeasurementCount, which lists every entity type the warp's " +
            "own statement reads.",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(
                    async () =>
                        await new RamMemory(
                            new ExampleIdentities(),
                            new VerifiedWarps(
                                new EmptyWarps()
                                    .With(new PostListedMeasurementCount())
                            )
                        )
                            .Projection(new AskedMeasurementCount())
                )
            ).Message
        );

    [Fact]
    public void Results_AreNone_WhenNoWarpWasGiven() =>
        Assert.True(
            new VerifiedWarps(new EmptyWarps())
                .Results(
                    new AllPosts(),
                    new RamMemory(new ExampleIdentities(), new EmptyWarps())
                        .Recall(),
                    new UnscopedConditions()
                )
                .Match(_ => false, _ => true)
        );

    [Fact]
    public void Result_IsNone_WhenNoWarpWasGiven() =>
        Assert.True(
            new VerifiedWarps(new EmptyWarps())
                .Result(
                    new PostCount(Guid.NewGuid()),
                    new RamMemory(new ExampleIdentities(), new EmptyWarps())
                        .Recall()
                )
                .Match(_ => false, _ => true)
        );

    [Fact]
    public void ReadTypes_AreTheWarps() =>
        Assert.Equal(
            new[] { typeof(User), typeof(Post), typeof(Comment) },
            new VerifiedWarps(
                new EmptyWarps()
                    .With(new HandWrittenUserFeed())
            )
                .ReadTypes(
                    new UserFeed(Guid.NewGuid(), 3)
                )
                .Match(named => named, _ => Type.EmptyTypes)
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Results_PassTheCheck_WhenTheScopeFiltersWhatTheWarpReadsPastIt(ITheoryMemories memories)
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
            await new ScopeMemory<Guid>(
                memory,
                new VerifiedWarps(
                    new EmptyWarps()
                        .With(
                            new LimitFirstLatestPosts(memory)
                        )
                ),
                new EmptyScopes<Guid>()
                    .With(new ConditionedAuthorScope()),
                reader
            )
                .Aggregate(
                    new LatestPosts(10)
                )
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Aggregate_Throws_WhenTheWarpLimitsBeforeTheScopeNarrows(ITheoryMemories memories)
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
            await new ScopeMemory<Guid>(
                memory,
                new VerifiedWarps(
                    new EmptyWarps()
                        .With(
                            new LimitFirstLatestPosts(memory)
                        )
                ),
                new EmptyScopes<Guid>()
                    .With(new ConditionedAuthorScope()),
                reader
            )
                .Aggregate(
                    new LatestPosts(1)
                )
                .ToListAsync()
        );
    }
}
