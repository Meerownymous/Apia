using Apia.Memory;
using Timelines.UseCases.Posts.SharedQueries;

namespace Timelines.UseCases.Posts.TaggedByOwner;

/// <summary>Lists the posts of the person that have a label across all their timelines, newest first.</summary>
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
    /// <summary>A person's wish to find all their posts with a label, in whichever timeline.</summary>
    public sealed record Wish(Guid OwnerId, string Label);
}
