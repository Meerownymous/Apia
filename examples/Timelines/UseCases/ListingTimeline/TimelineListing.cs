using Apia;
using Apia.Memory;
using OneOf;
using Timelines.Entities;
using Timelines.Query;

namespace Timelines.UseCases.ListingTimeline;

/// <summary>Lists the posts of a timeline of the person with their labels, newest first.</summary>
public sealed class TimelineListing(IRecall recall)
    : UseCaseEnvelope<ListTimeline, OneOf<IReadOnlyList<ListedPost>, NoSuchTimeline>>(
        new AsUseCase<ListTimeline, OneOf<IReadOnlyList<ListedPost>, NoSuchTimeline>>(async request =>
        {
            if (!await Owns(recall, request)) return new NoSuchTimeline(request.TimelineId);
            return await recall.Aggregate(new ListedPosts(new TimelinePosts(request.TimelineId))).ToListAsync();
        })
    )
{
    /// <summary>Whether the timeline the request names is one of the person's.</summary>
    private static async Task<bool> Owns(IRecall recall, ListTimeline request)
        => await recall.Vault<Timeline>().Entity(request.TimelineId)
            .Match(timeline => timeline.OwnerId == request.OwnerId, _ => false);
}
