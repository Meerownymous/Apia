using Apia.Memory;
using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.Posting;

namespace Timelines.UseCases.Posts.ByOwnerAndTag;

/// <summary>Lists the posts of the person that carry a label across all their timelines, newest first.</summary>
public sealed class PostsByOwnerAndTag(IRecall recall) : UseCaseEnvelope<PostsByOwnerAndTag.Wish, IReadOnlyList<PostWithLabels>>(
    async wish =>
        await recall
            .Aggregate(
                new PostsWithLabelsQuery(
                    new PostsByOwnerAndTagQuery(wish.OwnerId, wish.Label)
                )
            )
            .ToListAsync()
)
{
    /// <summary>A person's wish to find all their posts carrying a label, wherever they put them.</summary>
    public sealed record Wish(Guid OwnerId, string Label);

}
