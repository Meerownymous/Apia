using Apia;
using Apia.Memory;
using OneOf;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Timelines;

namespace Timelines.UseCases.Posts.ByTimeline;

/// <summary>Lists the posts of a person's timeline with their labels, the newest first.</summary>
public sealed class PostsByTimeline(IRecall recall)
    : UseCaseEnvelope<PostsByTimeline.Wish, OneOf<IReadOnlyList<PostAndLabels>, NoSuchTimeline>>(async wish =>
    {
        var known = await recall.Entities<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => true, _ => false);
        return !known
            ? new NoSuchTimeline(wish.TimelineId)
            : await recall.Aggregate(
                new PostsAndLabelsQuery(
                    new PostsByTimelineQuery(wish.TimelineId)
                )
            ).ToListAsync();
    })
{
    /// <summary>A person's wish to read the posts of one of their timelines.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId);
}
