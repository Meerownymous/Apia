using System.Linq.Expressions;
using Apia.Query;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Query;

public sealed class MatchingEntitiesQueryTests
{
    [Fact]
    public void ToString_NamesTheEntityAndEveryCondition()
    {
        Assert.Equal(
            "MatchingEntitiesQuery { Entity = Apia.Tests.Entities.Post, Conditions = [post => (post.LikeCount > 3)] }",
            new MatchingEntitiesQuery<Post>(
                new Expression<Func<Post, bool>>[] { post => post.LikeCount > 3 }
            ).ToString()
        );
    }
}
