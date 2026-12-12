using Apia;
using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;

namespace SocialNetwork.Discussion.UseCases.Likes.CountByPost;

/// <summary>The number of likes of a post.</summary>
public sealed class LikeCountByPostQuery(Guid postId) : ProjectionQueryEnvelope<int>(recall =>
    recall.Matching<Like>(like => like.PostId == postId)
        .CountAsync()
        .AsTask()
)
{
    private readonly Guid postId = postId;

    /// <summary>A warp of <see cref="LikeCountByPostQuery"/>, handed the post the query asks about.</summary>
    public abstract class WarpEnvelope(Func<Guid, IRecall, Task<int>> answer, Func<IScopes, bool> bypasses)
        : IProjectionWarp<LikeCountByPostQuery, int>
    {
        public bool Bypasses(IScopes scopes) => bypasses(scopes);

        public Task<int> Result(LikeCountByPostQuery query, IRecall recall) => answer(query.postId, recall);
    }
}
