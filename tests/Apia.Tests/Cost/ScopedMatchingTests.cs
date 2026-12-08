using Apia.Query;
using Apia.Ram;
using Apia.Scope;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Scoping;
using System.Linq.Expressions;
using Xunit;

namespace Apia.Tests.Cost;

/// <summary>How much of a scoped read reaches the entities beneath the scope, counted in conditions handed down.</summary>
public sealed class ScopedMatchingTests
{
    [Fact]
    public void Entities_Matching_HandsDownTheScopesConditionBesideTheCallers()
    {
        var asked = new List<IReadOnlyCollection<Expression<Func<Post, bool>>>>();
        new ScopedEntities<Post, Guid>(
            new RecordedEntities<Post>(
                new RamMemory(new ExampleIdentities(), new EmptyWarps())
                    .Recall()
                    .Entities<Post>(),
                asked
            ),
            new ConditionedAuthorScope(),
            Guid.NewGuid()
        )
            .Matching(post => post.LikeCount > 3);

        Assert.Equal(2, asked.Single().Count);
    }
}
