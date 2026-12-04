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

/// <summary>
/// How much of a scoped read reaches the vault beneath the scope. A scope that states its rule as a
/// condition used to hand only the caller's condition down and apply its own to what came back, so a
/// backend that could have narrowed the read itself sent every entity of the type and the process
/// discarded most of them. The cost is counted in conditions handed down, because what the process has
/// to discard is what the backend was never told.
/// </summary>
public sealed class ScopedMatchingTests
{
    [Fact]
    public void Vault_Matching_HandsDownTheScopesConditionBesideTheCallers()
    {
        var asked = new List<IReadOnlyCollection<Expression<Func<Post, bool>>>>();
        new ScopedVault<Post, Guid>(
                new RecordedVault<Post>(
                    new RamMemory(new ExampleIdentities(), new EmptyOverrides()).Recall().Vault<Post>(),
                    asked),
                new ConditionedAuthorScope(),
                Guid.NewGuid())
            .Matching(post => post.LikeCount > 3);

        Assert.Equal(2, asked.Single().Count);
    }
}
