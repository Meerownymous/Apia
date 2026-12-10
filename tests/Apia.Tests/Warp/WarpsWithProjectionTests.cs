using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>Warps extended by a projection warp answer its query, within the scopes it holds in.</summary>
public sealed class WarpsWithProjectionTests
{
    [Fact]
    public void Result_IsNone_ForAnotherProjection() =>
        Assert.True(
            new EmptyWarps()
                .With(
                    new GivenPostCountWarp(41)
                )
                .Result(
                    new MeasurementCountQuery(),
                    new RamMemory(new ExampleBlueprint())
                        .Recall()
                )
                .Match(_ => false, _ => true)
        );

    [Fact]
    public async Task WarpsWithin_KeepAWarpThatHolds() =>
        Assert.Equal(
            41,
            await new EmptyWarps()
                .With(
                    new GivenMeasurementCountWarp(41)
                )
                .WarpsWithin(
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
                .Result(
                    new MeasurementCountQuery(),
                    new RamMemory(new ExampleBlueprint())
                        .Recall()
                )
                .Match(result => result, _ => Task.FromResult(0))
        );

    [Fact]
    public void WarpsWithin_LeaveOutAWarpThatReadsWhatTheScopesCover() =>
        Assert.True(
            new EmptyWarps()
                .With(
                    new GivenPostCountWarp(41)
                )
                .WarpsWithin(
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
                .Result(
                    new PostCountQuery(Guid.NewGuid()),
                    new RamMemory(new ExampleBlueprint())
                        .Recall()
                )
                .Match(_ => false, _ => true)
        );

    [Fact]
    public void WarpsWithin_KeepTheAggregateWarpTheyExtend() =>
        Assert.True(
            new EmptyWarps()
                .With(new BlankUserFeedWarp())
                .With(
                    new GivenPostCountWarp(41)
                )
                .WarpsWithin(new EmptyScopes())
                .Results(
                    new UserFeedQuery(Guid.NewGuid(), 3),
                    new RamMemory(new ExampleBlueprint())
                        .Recall(),
                    new AlwaysTrue<UserPostSummary>()
                )
                .Match(_ => true, _ => false)
        );
}
