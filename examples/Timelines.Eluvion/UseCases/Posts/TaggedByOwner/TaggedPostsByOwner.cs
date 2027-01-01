using Apia.Memory;
using Eluvion.Seed;
using Eluvion.UseCase;

namespace Timelines.Eluvion.UseCases.Posts.TaggedByOwner;

/// <summary>Posts with a label from all timelines of a person, newest first.</summary>
public sealed class TaggedPostsByOwner(IRecall recall)
    : UseCaseEnvelope<TaggedPostsByOwner.Wish, IReadOnlyList<TaggedPostsByOwner.LabelledPost>>(seed =>
        seed
            .Craft(new WishAsPostsQuery())
            .Craft(new LabelledPosts(recall))
    )
{
    /// <summary>Wish to find all your own posts with a label.</summary>
    public sealed record Wish(Guid OwnerId, string Label);

    /// <summary>Text of a post with its labels, its time and the kind of what it shows.</summary>
    public sealed record LabelledPost(Guid PostId, Guid TimelineId, string Kind, string Text, DateTime PostedAt, IReadOnlyList<string> Labels);
}
