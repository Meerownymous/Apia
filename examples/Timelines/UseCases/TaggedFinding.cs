using Apia.Memory;
using Timelines.Query;

namespace Timelines.UseCases;

/// <summary>Finds the posts of the person that carry a label across all their timelines, newest first.</summary>
public sealed class TaggedFinding(IRecall recall) : UseCaseEnvelope<TaggedFinding.Wish, IReadOnlyList<ListedPost>>(
    async wish =>
        await recall.Aggregate(new ListedPosts(new PostsTagged(wish.OwnerId, wish.Label))).ToListAsync()
)
{
    /// <summary>A person's wish to find all their posts carrying a label, wherever they put them.</summary>
    public sealed record Wish(Guid OwnerId, string Label);
}
