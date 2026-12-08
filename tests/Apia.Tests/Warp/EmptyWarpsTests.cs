using Apia.Query;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>Warps holding nothing name no types for any question.</summary>
public sealed class EmptyWarpsTests
{
    [Fact]
    public void ReadTypes_AreNone_ForAnAggregate() =>
        Assert.True(
            new EmptyWarps()
                .ReadTypes(new AllPostsQuery())
                .Match(_ => false, _ => true)
        );

    [Fact]
    public void ReadTypes_AreNone_ForAProjection() =>
        Assert.True(
            new EmptyWarps()
                .ReadTypes(
                    new PostCountQuery(Guid.NewGuid())
                )
                .Match(_ => false, _ => true)
        );
}
