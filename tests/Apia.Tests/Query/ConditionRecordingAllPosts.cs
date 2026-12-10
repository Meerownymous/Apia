using System.Linq.Expressions;
using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="AllPostsQuery"/> answering through its recall and keeping each condition on posts it is
/// handed in the given list.
/// </summary>
public sealed class ConditionRecordingAllPosts(ICollection<Expression<Func<Post, bool>>> offered)
    : IAggregateWarp<AllPostsQuery, Post>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public IAsyncEnumerable<Post> Results(AllPostsQuery query, IRecall recall, ICondition<Post> condition)
    {
        offered.Add(
            condition.Statement()
        );
        return recall.All<Post>();
    }
}
