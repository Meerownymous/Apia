using Apia.Memory;
using Timelines.UseCases.Posts.SharedQueries;

namespace Timelines.UseCases.Posts.TaggedByOwner;

/// <summary>Lists the posts with a label in all timelines of a person, the newest first.</summary>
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
    /// <summary>A person's wish to find all their posts with a label.</summary>
    public sealed record Wish(Guid OwnerId, string Label);
}
