using Apia.Composition;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>Warps extended by an aggregate warp name that warp's types for its query and ask the warps they extend for every other.</summary>
public sealed class WarpsWithAggregateTests
{
    [Fact]
    public void ReadTypes_AreTheWarps_ForItsOwnQuery() =>
        Assert.Equal(
            new[] { typeof(User), typeof(Post), typeof(Comment) },
            new EmptyWarps()
                .With(new HandWrittenUserFeed())
                .ReadTypes(
                    new UserFeedQuery(Guid.NewGuid(), 3)
                )
                .Match(named => named, _ => Type.EmptyTypes)
        );

    [Fact]
    public void ReadTypes_AreNone_ForAnotherAggregate() =>
        Assert.True(
            new EmptyWarps()
                .With(new HandWrittenUserFeed())
                .ReadTypes(new AllPostsQuery())
                .Match(_ => false, _ => true)
        );

    [Fact]
    public void ReadTypes_ComeFromTheWarpsItExtends_ForAProjection() =>
        Assert.Equal(
            new[] { typeof(Post) },
            new EmptyWarps()
                .With(
                    new HandWrittenPostCount(41)
                )
                .With(new HandWrittenUserFeed())
                .ReadTypes(
                    new PostCountQuery(Guid.NewGuid())
                )
                .Match(named => named, _ => Type.EmptyTypes)
        );
}
