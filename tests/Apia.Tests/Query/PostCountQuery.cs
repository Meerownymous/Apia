using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many posts one author has written.</summary>
public sealed class PostCountQuery(Guid authorId) : ProjectionQueryEnvelope<int>(
    async recall =>
        await recall.All<Post>()
            .CountAsync(post => post.AuthorId == authorId)
)
{
    private readonly Guid authorId = authorId;

    /// <summary>A warp of <see cref="PostCountQuery"/>, handed the author the query asks about.</summary>
    public abstract class WarpEnvelope(Func<Guid, IRecall, Task<int>> answer, Func<IScopes, bool> holds)
        : IProjectionWarp<PostCountQuery, int>
    {
        /// <summary>A warp that holds within every scope.</summary>
        public WarpEnvelope(Func<Guid, IRecall, Task<int>> answer) : this(answer, _ => true)
        {
        }

        public bool HoldsWithin(IScopes scopes) => holds(scopes);

        public Task<int> Result(PostCountQuery query, IRecall recall) => answer(query.authorId, recall);
    }
}
