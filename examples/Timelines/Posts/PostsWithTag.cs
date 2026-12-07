using Apia.Memory;
using Timelines.UseCases;

namespace Timelines.Posts;

/// <summary>The posts of the person that carry a label across all their timelines, newest first.</summary>
public sealed class PostsWithTag(IRecall recall) : UseCaseEnvelope<PostsWithTag.Wish, IReadOnlyList<ListedPost>>(
    async wish =>
        await recall
            .Aggregate(
                new ListedPosts(
                    new OwnedPostsTagged(wish.OwnerId, wish.Label)
                )
            )
            .ToListAsync()
)
{
    /// <summary>A person's wish to find all their posts carrying a label, wherever they put them.</summary>
    public sealed record Wish(Guid OwnerId, string Label);
}
