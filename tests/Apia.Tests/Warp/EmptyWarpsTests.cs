using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>Tests that empty warps answer no query.</summary>
public sealed class EmptyWarpsTests
{
    [Fact]
    public void Results_AreNone_ForAnAggregate() =>
        Assert.True(
            new EmptyWarps()
                .Results(
                    new AllPostsQuery(),
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    ).Recall(),
                    new EmptyScopes()
                ).Match(_ => false, none => true)
        );

    [Fact]
    public void Result_IsNone_ForAProjection() =>
        Assert.True(
            new EmptyWarps()
                .Result(
                    new PostCountQuery(Guid.NewGuid()),
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    ).Recall(),
                    new EmptyScopes()
                ).Match(_ => false, none => true)
        );
}
