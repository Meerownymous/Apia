using System.Linq.Expressions;
using Apia.Query;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Query;

/// <summary>A query for matching entities prints the type it reads and its conditions.</summary>
public sealed class MatchingEntitiesQueryTests
{
    [Fact]
    public void ToString_NamesTheEntityTypeAndEveryCondition()
    {
        Assert.Equal(
            "MatchingEntitiesQuery { EntityType = Apia.Tests.Entities.Post, Conditions = [post => (post.LikeCount > 3)] }",
            new MatchingEntitiesQuery<Post>(
                new Expression<Func<Post, bool>>[] { post => post.LikeCount > 3 }
            )
                .ToString()
        );
    }
}
