using Apia;
using Apia.Memory;
using OneOf;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Timelines;

namespace Timelines.UseCases.Posts.ByTimeline;

/// <summary>Lists the posts of a timeline of the person with their labels, newest first.</summary>
public sealed class PostsByTimeline(IRecall recall)
    : UseCaseEnvelope<PostsByTimeline.Wish, OneOf<IReadOnlyList<PostAndLabels>, NoSuchTimeline>>(async wish =>
    {
        var owns = await Owns(recall, wish);
        return !owns
            ? new NoSuchTimeline(wish.TimelineId)
            : await recall.Aggregate(
                new PostsAndLabelsQuery(
                    new TimelinePostsQuery(wish.TimelineId)
                )
            )
                .ToListAsync();
    })
{
    /// <summary>A person's wish to read the posts of one of their timelines.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId);

    /// <summary>Whether the timeline is the person's, read by id, so the commit protects the answer.</summary>
    private static async Task<bool> Owns(IRecall recall, Wish wish) => await
        recall.Entity<Timeline>(wish.TimelineId)
            .Match(timeline => timeline.OwnerId == wish.OwnerId, _ => false);
}
