using Apia.Memory;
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
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    )
                        .Recall()
                )
                .Match(_ => false, none => true)
        );

    [Fact]
    public void Bypasses_IsFalse_WhenTheScopesCoverNothingTheWarpReads() =>
        Assert.False(
            new EmptyWarps()
                .With(
                    new GivenMeasurementCountWarp(41)
                )
                .Bypasses(
                    new MeasurementCountQuery(),
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
        );

    [Fact]
    public void Bypasses_IsTrue_WhenTheScopesCoverWhatTheWarpReads() =>
        Assert.True(
            new EmptyWarps()
                .With(
                    new GivenPostCountWarp(41)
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
    public void Bypasses_IsFalse_ForAnotherProjection() =>
        Assert.False(
            new EmptyWarps()
                .With(
                    new GivenPostCountWarp(41)
                )
                .Bypasses(
                    new MeasurementCountQuery(),
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
        );

    [Fact]
    public void Bypasses_IsTrue_WhenTheScopesCoverWhatTheAggregateWarpTheyExtendReads() =>
        Assert.True(
            new EmptyWarps()
                .With(new BlankUserFeedWarp())
                .With(
                    new GivenPostCountWarp(41)
                )
                .Bypasses(
                    new UserFeedQuery(Guid.NewGuid(), 3),
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
        );
}
