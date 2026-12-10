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
                    new RamMemory(new ExampleBlueprint())
                        .Recall(),
                    new AlwaysTrue<Post>()
                )
                .Match(_ => false, _ => true)
        );

    [Fact]
    public void WarpsWithin_KeepAWarpThatHolds() =>
        Assert.True(
            new EmptyWarps()
                .With(new BlankUserFeedWarp())
                .WarpsWithin(new EmptyScopes())
                .Results(
                    new UserFeedQuery(Guid.NewGuid(), 3),
                    new RamMemory(new ExampleBlueprint())
                        .Recall(),
                    new AlwaysTrue<UserPostSummary>()
                )
                .Match(_ => true, _ => false)
        );

    [Fact]
    public void WarpsWithin_LeaveOutAWarpThatReadsWhatTheScopesCover() =>
        Assert.True(
            new EmptyWarps()
                .With(new BlankUserFeedWarp())
                .WarpsWithin(
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
                .Results(
                    new UserFeedQuery(Guid.NewGuid(), 3),
                    new RamMemory(new ExampleBlueprint())
                        .Recall(),
                    new AlwaysTrue<UserPostSummary>()
                )
                .Match(_ => false, _ => true)
        );

    [Fact]
    public async Task WarpsWithin_KeepTheProjectionWarpTheyExtend() =>
        Assert.Equal(
            41,
            await new EmptyWarps()
                .With(
                    new GivenPostCountWarp(41)
                )
                .With(new BlankUserFeedWarp())
                .WarpsWithin(new EmptyScopes())
                .Result(
                    new PostCountQuery(Guid.NewGuid()),
                    new RamMemory(new ExampleBlueprint())
                        .Recall()
                )
                .Match(result => result, _ => Task.FromResult(0))
        );
}
