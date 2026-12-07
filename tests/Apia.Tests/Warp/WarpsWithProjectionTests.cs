using Apia.Composition;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>Warps extended by a projection warp name that warp's types for its query and ask the warps they extend for every other.</summary>
public sealed class WarpsWithProjectionTests
{
    [Fact]
    public void ReadTypes_AreTheWarps_ForItsOwnQuery() =>
        Assert.Equal(
            new[] { typeof(Post) },
            new EmptyWarps()
                .With(
                    new HandWrittenPostCount(41)
                )
                .ReadTypes(
                    new PostCountQuery(Guid.NewGuid())
                )
                .Match(named => named, _ => Type.EmptyTypes)
        );

    [Fact]
    public void ReadTypes_AreNone_ForAnotherProjection() =>
        Assert.True(
            new EmptyWarps()
                .With(
                    new HandWrittenPostCount(41)
                )
                .ReadTypes(new MeasurementCountQuery())
                .Match(_ => false, _ => true)
        );

    [Fact]
    public void ReadTypes_ComeFromTheWarpsItExtends_ForAnAggregate() =>
        Assert.Equal(
            new[] { typeof(User), typeof(Post), typeof(Comment) },
            new EmptyWarps()
                .With(new HandWrittenUserFeed())
                .With(
                    new HandWrittenPostCount(41)
                )
                .ReadTypes(
                    new UserFeedQuery(Guid.NewGuid(), 3)
                )
                .Match(named => named, _ => Type.EmptyTypes)
        );
}
