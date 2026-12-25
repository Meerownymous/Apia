using Apia.Memory;
using Timelines.UseCases.Posts.SharedQueries;

namespace Timelines.UseCases.Posts.TaggedByOwner;

/// <summary>Posts with a label in all timelines of a person, newest first.</summary>
public sealed class TaggedPostsByOwner(IRecall recall) : UseCaseEnvelope<TaggedPostsByOwner.Wish, IReadOnlyList<PostAndLabels>>(
    async wish =>
        await recall
            .Aggregate(
                new PostsAndLabelsQuery(
                    new TaggedPostsQuery(wish.OwnerId, wish.Label)
                )
            ).ToListAsync()
)
{
    /// <summary>Wish to find all own posts with a label.</summary>
    public sealed record Wish(Guid OwnerId, string Label);
}
