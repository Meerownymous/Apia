using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>Empty warps answer no query, within scopes neither.</summary>
public sealed class EmptyWarpsTests
{
    [Fact]
    public void Results_AreNone_ForAnAggregate() =>
        Assert.True(
            new EmptyWarps()
                .WarpsWithin(new EmptyScopes())
                .Results(
                    new AllPostsQuery(),
                    new RamMemory(new ExampleBlueprint())
                        .Recall(),
                    new AlwaysTrue<Post>()
                )
                .Match(_ => false, _ => true)
        );

    [Fact]
    public void Result_IsNone_ForAProjection() =>
        Assert.True(
            new EmptyWarps()
                .WarpsWithin(new EmptyScopes())
                .Result(
                    new PostCountQuery(Guid.NewGuid()),
                    new RamMemory(new ExampleBlueprint())
                        .Recall()
                )
                .Match(_ => false, _ => true)
        );
}
