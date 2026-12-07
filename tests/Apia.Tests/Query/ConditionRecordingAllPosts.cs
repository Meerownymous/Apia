using System.Linq.Expressions;
using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="AllPostsQuery"/> that keeps each condition on posts it is offered in the given list.</summary>
public sealed class ConditionRecordingAllPosts(ICollection<Expression<Func<Post, bool>>> offered)
    : IAggregateWarp<AllPostsQuery, Post>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public IAsyncEnumerable<Post> Results(AllPostsQuery query, IRecall recall, IConditions conditions)
    {
        offered.Add(
            conditions.Condition<Post>()
                .Statement()
        );
        return recall.Vault<Post>()
            .All();
    }
}
