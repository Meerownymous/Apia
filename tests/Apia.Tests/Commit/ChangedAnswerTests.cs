using Apia.Memory.Branch.Commit;
using Apia.Query;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Commit;

/// <summary>A changed answer prints the query it names.</summary>
public sealed class ChangedAnswerTests
{
    [Fact]
    public void ToString_NamesTheQueryAsItPrints()
    {
        Assert.Equal(
            "ChangedAnswer { Query = AllEntitiesQuery { EntityType = Apia.Tests.Entities.Post } }",
            new ChangedAnswer($"{new AllEntitiesQuery<Post>()}")
                .ToString()
        );
    }
}
