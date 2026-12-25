using Apia.Memory.Scope;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Scope;

public sealed class ScopedProjectionQueryTests
{
    [Fact]
    public void ToString_IsTheGivenQuery() =>
        Assert.Equal(
            $"{new PostCountQuery(Guid.NewGuid())}",
            $"{new ScopedProjectionQuery<int>(new PostCountQuery(Guid.NewGuid()), new EmptyScopes())}"
        );
}
