using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The most recent posts, as many as the limit names.</summary>
public sealed class LatestPostsQuery(int limit) : AggregateQueryEnvelope<Post>(
    recall =>
        recall.Vault<Post>()
            .All()
            .OrderByDescending(post => post.CreatedAt)
            .Take(limit)
)
{
    private readonly int limit = limit;

    /// <summary>A warp of <see cref="LatestPostsQuery"/>, handed the limit the query asks with.</summary>
    public abstract class WarpEnvelope : IAggregateWarp<LatestPostsQuery, Post>
    {
        private readonly Func<int, IRecall, IConditions, IAsyncEnumerable<Post>> answer;
        private readonly Type[] read;

        /// <summary>The warp answering as the lambda does, whose own statement reads the given types.</summary>
        public WarpEnvelope(Func<int, IRecall, IConditions, IAsyncEnumerable<Post>> answer, params Type[] read)
        {
            this.answer = answer;
            this.read = read;
        }

        public IEnumerable<Type> ReadTypes() => read;

        public IAsyncEnumerable<Post> Results(LatestPostsQuery query, IRecall recall, IConditions conditions) =>
            answer(query.limit, recall, conditions);
    }
}
