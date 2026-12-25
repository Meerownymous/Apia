using Apia.Query;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Query;

/// <summary>Tests that a count query prints what it counts and its conditions.</summary>
public sealed class CountQueryTests
{
    [Fact]
    public void ToString_NamesTheEntityAndEveryCondition() =>
        Assert.Equal(
            "CountQuery { Entity = Apia.Tests.Entities.Post, Conditions = [post => (post.LikeCount > 3)] }",
            new CountQuery<Post>(post => post.LikeCount > 3)
                .ToString()
        );
}
