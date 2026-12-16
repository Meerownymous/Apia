using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Scope;

public sealed class ScopedAggregateQueryTests
{
    [Fact]
    public void ToString_IsTheGivenQuery() =>
        Assert.Equal(
            $"{new AllPostsQuery()}",
            $"{new ScopedAggregateQuery<Post>(new AllPostsQuery(), new EmptyScopes())}"
        );
}
