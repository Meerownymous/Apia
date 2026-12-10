using Apia.Query;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Query;

/// <summary>A query for all entities prints what it reads.</summary>
public sealed class AllEntitiesQueryTests
{
    [Fact]
    public void ToString_NamesTheEntityType()
    {
        Assert.Equal(
            "AllEntitiesQuery { EntityType = Apia.Tests.Entities.Post }",
            new AllEntitiesQuery<Post>()
                .ToString()
        );
    }
}
