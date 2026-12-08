using Apia.Query;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Query;

/// <summary>The read of a whole type prints the type it reads.</summary>
public sealed class AllEntitiesTests
{
    [Fact]
    public void ToString_NamesTheEntityType()
    {
        Assert.Equal(
            "AllEntities { EntityType = Post }",
            new AllEntities<Post>()
                .ToString()
        );
    }
}
