using Apia;
using Apia.Memory;
using OneOf;
using Timelines.UseCases.Posts.Shared;
using Timelines.UseCases.Timelines.Data;

namespace Timelines.UseCases.Timelines.TimelineListing;

/// <summary>Lists the posts of a timeline of the person with their labels, newest first.</summary>
public sealed class TimelineListing(IRecall recall)
    : UseCaseEnvelope<TimelineListing.Wish, OneOf<IReadOnlyList<ListedPost>, NoSuchTimeline>>(async wish =>
    {
        var owns = await Owns(recall, wish);
        return !owns
            ? new NoSuchTimeline(wish.TimelineId)
            : await recall.Aggregate(
                new ListedPosts(
                    new TimelinePosts(wish.TimelineId)
                )
            )
                .ToListAsync();
    })
{
    /// <summary>A person's wish to read the posts of one of their timelines.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId);

    /// <summary>Whether the timeline the wish names is one of the person's.</summary>
    private static async Task<bool> Owns(IRecall recall, Wish wish) => await
        recall.Vault<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => timeline.OwnerId == wish.OwnerId, _ => false);
}
