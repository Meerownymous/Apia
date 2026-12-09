using Apia.Composition;
using Apia.Query;
using Apia.Ram;
using Apia.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>A warp supplied at composition answers the query a use case asks unchanged.</summary>
public sealed class WarpTests
{
    [Fact]
    public async Task Aggregate_Results_ComeFromTheWarp_WhenOneWasGiven()
    {
        var answer = new Post(Guid.NewGuid(), Guid.NewGuid(), "from the backend", 0, DateTime.UtcNow);
        var memory = new RamMemory(
            new ExampleIdentities(),
            new EmptyWarps()
                .With(
                    new HandWrittenAllPosts(answer)
                )
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "from the store", 0, DateTime.UtcNow)
        );
        await branch.Commit();

        Assert.Equal(
            answer,
            (
                await memory.Aggregate(new AllPostsQuery())
                    .ToListAsync()
            )
                .Single()
        );
    }

    [Fact]
    public async Task Aggregate_Results_ComeFromTheQuery_WhenNoWarpWasGiven()
    {
        var memory = new RamMemory(new ExampleIdentities(), new EmptyWarps());
        var stored = new Post(Guid.NewGuid(), Guid.NewGuid(), "from the store", 0, DateTime.UtcNow);
        var branch = memory.Branches()
            .Branch();
        await branch.Save(stored);
        await branch.Commit();

        Assert.Equal(
            stored,
            (
                await memory.Aggregate(new AllPostsQuery())
                    .ToListAsync()
            )
                .Single()
        );
    }

    [Fact]
    public async Task Aggregate_Results_AnswerTheUserAndTheLimitTheQueryNamed()
    {
        var user = Guid.NewGuid();
        var memory = new RamMemory(
            new ExampleIdentities(),
            new EmptyWarps()
                .With(new HandWrittenUserFeed())
        );

        Assert.Equal(
            new[] { user.ToString(), user.ToString(), user.ToString() },
            (
                await memory.Aggregate(
                    new UserFeedQuery(user, 3)
                )
                    .ToListAsync()
            )
                .Select(summary => summary.AuthorName)
        );
    }

    [Fact]
    public async Task Projection_Result_ComesFromTheWarp_WhenOneWasGiven()
    {
        var memory = new RamMemory(
            new ExampleIdentities(),
            new EmptyWarps()
                .With(
                    new HandWrittenPostCount(41)
                )
        );

        Assert.Equal(
            41,
            await memory.Projection(
                new PostCountQuery(Guid.NewGuid())
            )
        );
    }

    [Fact]
    public async Task Projection_Result_ComesFromTheWarp_WhenTheScopedMemoryWasGivenOne() =>
        Assert.Equal(
            41,
            await new ScopedMemory<Guid>(
                new RamMemory(new ExampleIdentities(), new EmptyWarps()),
                new EmptyWarps()
                    .With(
                        new HandWrittenMeasurementCount(41)
                    ),
                new EmptyScopes<Guid>()
                    .With(new AuthorScope()),
                Guid.NewGuid()
            )
                .Projection(new MeasurementCountQuery())
        );

    [Fact]
    public async Task Projection_Result_ComesFromTheQuery_WhenTheScopedMemoryWasGivenNoWarp() =>
        Assert.Equal(
            0,
            await new ScopedMemory<Guid>(
                new RamMemory(
                    new ExampleIdentities(),
                    new EmptyWarps()
                        .With(
                            new HandWrittenPostCount(41)
                        )
                ),
                new EmptyWarps(),
                new EmptyScopes<Guid>()
                    .With(new AuthorScope()),
                Guid.NewGuid()
            )
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );
}
