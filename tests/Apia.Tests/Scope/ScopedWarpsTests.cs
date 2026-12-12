using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>Warps behind a scope answer where their warp bypasses none of it and the scope can test what they return.</summary>
public sealed class ScopedWarpsTests
{
    [Fact]
    public void Result_IsNone_WhenTheProjectionsWarpReadsWhatTheScopeCovers() =>
        Assert.True(
            new ScopedWarps(
                new EmptyWarps()
                    .With(
                        new GivenPostCountWarp(41)
                    ),
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            ).Result(
                new PostCountQuery(Guid.NewGuid()),
                new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                ).Recall()
            ).Match(_ => false, none => true)
        );

    [Fact]
    public async Task Result_IsTheWarps_WhenTheScopeOfWhatTheProjectionReadsIncludesEveryEntity() =>
        Assert.Equal(
            41,
            await new ScopedWarps(
                new EmptyWarps()
                    .With(
                        new GivenPostCountWarp(41)
                    ),
                new EmptyScopes()
                    .With(
                        new ChangeForbiddingScope<Post>(
                            new UnrestrictedScope<Post>()
                        )
                    )
            ).Result(
                new PostCountQuery(Guid.NewGuid()),
                new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                ).Recall()
            ).Match(count => count, _ => Task.FromResult(0))
        );

    [Fact]
    public void Results_AreTheWarps_WhenTheScopeOfWhatTheAggregateReadsIncludesEveryEntity() =>
        Assert.True(
            new ScopedWarps(
                new EmptyWarps()
                    .With(new BlankUserFeedWarp()),
                new EmptyScopes()
                    .With(
                        new UnrestrictedScope<Post>()
                    )
            ).Results(
                new UserFeedQuery(Guid.NewGuid(), 3),
                new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                ).Recall(),
                new AlwaysTrue<UserPostSummary>()
            ).Match(results => true, _ => false)
        );

    [Fact]
    public void Results_AreTheWarps_WhenTheScopeCoversOnlyWhatTheAggregateReturns() =>
        Assert.True(
            new ScopedWarps(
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
            ).Results(
                new AllPostsQuery(),
                new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                ).Recall(),
                new AlwaysTrue<Post>()
            ).Match(results => true, _ => false)
        );

    [Fact]
    public void Results_AreNone_WhenTheScopeOfTheResultsStatesNoCondition() =>
        Assert.True(
            new ScopedWarps(
                new EmptyWarps()
                    .With(
                        new GivenAllPostsWarp(
                            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                        )
                    ),
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            ).Results(
                new AllPostsQuery(),
                new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                ).Recall(),
                new AlwaysTrue<Post>()
            ).Match(_ => false, none => true)
        );

    [Fact]
    public void Results_AreNone_WhenTheAggregatesWarpReadsWhatTheScopeCovers() =>
        Assert.True(
            new ScopedWarps(
                new EmptyWarps()
                    .With(new BlankUserFeedWarp()),
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            ).Results(
                new UserFeedQuery(Guid.NewGuid(), 3),
                new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                ).Recall(),
                new AlwaysTrue<UserPostSummary>()
            ).Match(_ => false, none => true)
        );
}
