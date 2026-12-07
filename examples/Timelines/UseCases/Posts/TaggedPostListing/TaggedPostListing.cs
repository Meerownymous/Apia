using Apia.Memory;
using Timelines.UseCases.Posts.Shared;

namespace Timelines.UseCases.Posts.TaggedPostListing;

/// <summary>Lists the posts of the person that carry a label across all their timelines, newest first.</summary>
public sealed class TaggedPostListing(IRecall recall) : UseCaseEnvelope<TaggedPostListing.Wish, IReadOnlyList<ListedPost>>(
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
