using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>Warps extended by a projection warp answer its query within the scopes they are handed.</summary>
public sealed class WarpsWithProjectionTests
{
    [Fact]
    public void Result_IsNone_ForAnotherProjection() =>
        Assert.True(
            new EmptyWarps()
                .With(
                    new GivenPostCountWarp(41)
                ).Result(
                    new MeasurementCountQuery(),
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    ).Recall(),
                    new EmptyScopes()
                ).Match(_ => false, none => true)
        );

    [Fact]
    public async Task Result_IsTheAnswerOfTheWarpMadeForTheQuery() =>
        Assert.Equal(
            41,
            await new EmptyWarps()
                .With(
                    new GivenPostCountWarp(41)
                ).Result(
                    new PostCountQuery(Guid.NewGuid()),
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    ).Recall(),
                    new EmptyScopes()
                ).Match(result => result, _ => Task.FromResult(-1))
        );

    [Fact]
    public async Task Results_AreTheAnswerOfTheAggregateWarpTheyExtend() =>
        Assert.Equal(
            3,
            await new EmptyWarps()
                .With(new BlankUserFeedWarp())
                .With(
                    new GivenPostCountWarp(41)
                ).Results(
                    new UserFeedQuery(Guid.NewGuid(), 3),
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    ).Recall(),
                    new EmptyScopes()
                ).Match(results => results, _ => AsyncEnumerable.Empty<UserPostSummary>())
                .CountAsync()
        );
}
