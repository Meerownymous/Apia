using Apia.Memory;
using Timelines.UseCases.Posts.SharedQueries;

namespace Timelines.UseCases.Posts.ByOwnerAndTag;

/// <summary>Lists the posts of the person that carry a label across all their timelines, newest first.</summary>
public sealed class PostsByOwnerAndTag(IRecall recall) : UseCaseEnvelope<PostsByOwnerAndTag.Wish, IReadOnlyList<PostAndLabels>>(
    async wish =>
        await recall
            .Aggregate(
                new PostsAndLabelsQuery(
                    new PostsByOwnerAndTagQuery(wish.OwnerId, wish.Label)
                )
            )
            .ToListAsync()
)
{
    /// <summary>A person's wish to find all their posts carrying a label, wherever they put them.</summary>
    public sealed record Wish(Guid OwnerId, string Label);

}
