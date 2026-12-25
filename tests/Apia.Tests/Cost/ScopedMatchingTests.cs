using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Scoping;
using System.Linq.Expressions;
using Xunit;

namespace Apia.Tests.Cost;

/// <summary>Tests of which conditions a scoped read passes on to the entities inside.</summary>
public sealed class ScopedMatchingTests
{
    [Fact]
    public void Entities_Matching_HandsDownTheScopesConditionBesideTheCallers()
    {
        var askedConditions = new List<IReadOnlyCollection<Expression<Func<Post, bool>>>>();
        new ScopedEntities<Post>(
            new ConditionNotingEntities<Post>(
                new DeterminismVerifyingMemory(
                    new RamMemory(new ExampleBlueprint())
                ).Recall()
                    .Entities<Post>(),
                askedConditions
            ),
            new EntityScope<Post>(
                new OwnerScopes<Post>(post => post.AuthorId, Guid.NewGuid())
            )
        ).Matching(post => post.LikeCount > 3);

        Assert.Equal(2, askedConditions.Single().Count);
    }
}
