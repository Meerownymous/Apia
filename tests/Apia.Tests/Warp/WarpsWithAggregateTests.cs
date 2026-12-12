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

namespace Apia.Tests.Warp;

/// <summary>Warps extended by an aggregate warp answer its query, within the scopes it holds in.</summary>
public sealed class WarpsWithAggregateTests
{
    [Fact]
    public void Results_AreNone_ForAnotherAggregate() =>
        Assert.True(
            new EmptyWarps()
                .With(new BlankUserFeedWarp())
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
    public void Bypasses_IsFalse_WhenTheScopesCoverNothingTheWarpReads() =>
        Assert.False(
            new EmptyWarps()
                .With(new BlankUserFeedWarp())
                .Bypasses(
                    new UserFeedQuery(Guid.NewGuid(), 3),
                    new EmptyScopes()
                )
        );

    [Fact]
    public void Bypasses_IsTrue_WhenTheScopesCoverWhatTheWarpReads() =>
        Assert.True(
            new EmptyWarps()
                .With(new BlankUserFeedWarp())
                .Bypasses(
                    new UserFeedQuery(Guid.NewGuid(), 3),
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
        );

    [Fact]
    public void Bypasses_IsFalse_ForAnotherAggregate() =>
        Assert.False(
            new EmptyWarps()
                .With(new BlankUserFeedWarp())
                .Bypasses(
                    new AllPostsQuery(),
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
        );

    [Fact]
    public void Bypasses_IsTrue_WhenTheScopesCoverWhatTheProjectionWarpTheyExtendReads() =>
        Assert.True(
            new EmptyWarps()
                .With(
                    new GivenPostCountWarp(41)
                )
                .With(new BlankUserFeedWarp())
                .Bypasses(
                    new PostCountQuery(Guid.NewGuid()),
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
        );
}
