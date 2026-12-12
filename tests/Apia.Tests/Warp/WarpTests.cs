using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>A warp given to a memory answers its query, which stays as it is.</summary>
public sealed class WarpTests
{
    [Fact]
    public async Task Aggregate_Results_ComeFromTheWarp_WhenOneWasGiven()
    {
        var answer = new Post(Guid.NewGuid(), Guid.NewGuid(), "from the backend", 0, DateTime.UtcNow);
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(
                new EmptyWarps()
                    .With(
                        new GivenAllPostsWarp(answer)
                    ),
                new ExampleBlueprint()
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
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        );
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

        Assert.Equal(
            new[] { user.ToString(), user.ToString(), user.ToString() },
            (
                await new DeterminismVerifyingMemory(
                    new RamMemory(
                        new EmptyWarps()
                            .With(new BlankUserFeedWarp()),
                        new ExampleBlueprint()
                    )
                )
                    .Aggregate(
                        new UserFeedQuery(user, 3)
                    )
                    .ToListAsync()
            )
                .Select(summary => summary.AuthorName)
        );
    }

    [Fact]
    public async Task Projection_Result_ComesFromTheWarp_WhenOneWasGiven() =>
        Assert.Equal(
            41,
            await new DeterminismVerifyingMemory(
                new RamMemory(
                    new EmptyWarps()
                        .With(
                            new GivenPostCountWarp(41)
                        ),
                    new ExampleBlueprint()
                )
            )
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );

    [Fact]
    public async Task Projection_Result_ComesFromTheWarp_WhenTheScopedMemoryWasGivenOne() =>
        Assert.Equal(
            41,
            await new ScopedMemory(
                new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                ),
                new EmptyWarps()
                    .With(
                        new GivenMeasurementCountWarp(41)
                    ),
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            )
                .Projection(new MeasurementCountQuery())
        );

    [Fact]
    public async Task Projection_Result_ComesFromTheQuery_WhenTheScopedMemoryWasGivenNoWarp() =>
        Assert.Equal(
            0,
            await new ScopedMemory(
                new DeterminismVerifyingMemory(
                    new RamMemory(
                        new EmptyWarps()
                            .With(
                                new GivenPostCountWarp(41)
                            ),
                        new ExampleBlueprint()
                    )
                ),
                new EmptyWarps(),
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            )
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );
}
