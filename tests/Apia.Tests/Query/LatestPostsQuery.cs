using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The most recent posts, as many as the limit names.</summary>
public sealed class LatestPostsQuery(int limit) : AggregateQueryEnvelope<Post>(
    recall =>
        recall.All<Post>()
            .OrderByDescending(post => post.CreatedAt)
            .Take(limit)
)
{
    private readonly int limit = limit;

    /// <summary>A warp of <see cref="LatestPostsQuery"/>, handed the limit the query asks with.</summary>
    public abstract class WarpEnvelope(Func<int, IRecall, ICondition<Post>, IAsyncEnumerable<Post>> answer, Func<IScopes, bool> holds)
        : IAggregateWarp<LatestPostsQuery, Post>
    {
        /// <summary>A warp that holds within every scope.</summary>
        public WarpEnvelope(Func<int, IRecall, ICondition<Post>, IAsyncEnumerable<Post>> answer) : this(answer, _ => true)
        {
        }

        public bool HoldsWithin(IScopes scopes) => holds(scopes);

        public IAsyncEnumerable<Post> Results(LatestPostsQuery query, IRecall recall, ICondition<Post> condition) =>
            answer(query.limit, recall, condition);
    }
}
