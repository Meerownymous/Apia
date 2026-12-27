using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Warp;

public sealed class WarpsOfProjectionTests
{
    [Fact]
    public void Result_IsNone_ForAnotherProjection() =>
        Assert.True(
            new GivenPostCountWarp(41)
                .AsWarps()
                .Result(
                    new MeasurementCountQuery(),
                    new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                        .Recall(),
                    new EmptyScopes()
                ).Match(_ => false, none => true)
        );

    [Fact]
    public async Task Result_IsTheAnswerOfTheWarpMadeForTheQuery() =>
        Assert.Equal(
            41,
            await new GivenPostCountWarp(41)
                .AsWarps()
                .Result(
                    new PostCountQuery(Guid.NewGuid()),
                    new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                        .Recall(),
                    new EmptyScopes()
                ).Match(result => result, _ => Task.FromResult(-1))
        );

    [Fact]
    public void Results_AreNone_ForAProjectionWarp() =>
        Assert.True(
            new GivenPostCountWarp(41)
                .AsWarps()
                .Results(
                    new AllPostsQuery(),
                    new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                        .Recall(),
                    new EmptyScopes()
                ).Match(_ => false, none => true)
        );
}
