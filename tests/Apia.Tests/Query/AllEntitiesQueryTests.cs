using Apia.Query;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Query;

public sealed class AllEntitiesQueryTests
{
    [Fact]
    public void ToString_NamesTheEntity()
    {
        Assert.Equal(
            "AllEntitiesQuery { Entity = Apia.Tests.Entities.Post }",
            new AllEntitiesQuery<Post>()
                .ToString()
        );
    }
}
