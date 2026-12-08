using System.Linq.Expressions;
using Apia.Query;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Query;

/// <summary>A narrowed read prints the type it reads and its conditions.</summary>
public sealed class MatchingEntitiesTests
{
    [Fact]
    public void ToString_NamesTheEntityTypeAndEveryCondition()
    {
        Assert.Equal(
            "MatchingEntities { EntityType = Post, Conditions = [post => (post.LikeCount > 3)] }",
            new MatchingEntities<Post>(
                new Expression<Func<Post, bool>>[] { post => post.LikeCount > 3 }
            )
                .ToString()
        );
    }
}
