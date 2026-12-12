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

/// <summary>Empty warps answer no query and bypass no scope.</summary>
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
                    )
                        .Recall(),
                    new AlwaysTrue<Post>()
                )
                .Match(_ => false, none => true)
        );

    [Fact]
    public void Result_IsNone_ForAProjection() =>
        Assert.True(
            new EmptyWarps()
                .Result(
                    new PostCountQuery(Guid.NewGuid()),
                    new DeterminismVerifyingMemory(
                        new RamMemory(new ExampleBlueprint())
                    )
                        .Recall()
                )
                .Match(_ => false, none => true)
        );

    [Fact]
    public void Bypasses_IsFalse_ForAnAggregate() =>
        Assert.False(
            new EmptyWarps()
                .Bypasses(
                    new AllPostsQuery(),
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
        );

    [Fact]
    public void Bypasses_IsFalse_ForAProjection() =>
        Assert.False(
            new EmptyWarps()
                .Bypasses(
                    new PostCountQuery(Guid.NewGuid()),
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
        );
}
