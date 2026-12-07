using Apia.Memory;
using OneOf;
using Timelines.Entities;

namespace Timelines.UseCases.ListingTimeline;

/// <summary>Lists the posts of a timeline of the person with their labels, newest first.</summary>
public sealed class TimelineListing(IRecall recall)
    : UseCaseEnvelope<ListTimeline, OneOf<IReadOnlyList<ListedPost>, NoSuchTimeline>>(
        new AsUseCase<ListTimeline, OneOf<IReadOnlyList<ListedPost>, NoSuchTimeline>>(async request =>
            await (await recall.Vault<Timeline>().Entity(request.TimelineId))
                .Match(
                    timeline => timeline.OwnerId == request.OwnerId
                        ? Listed(recall, request.TimelineId)
                        : Unknown(request),
                    _ => Unknown(request)
                )
        )
    )
{
    private static async Task<OneOf<IReadOnlyList<ListedPost>, NoSuchTimeline>> Listed(IRecall recall, Guid timelineId)
        => await recall
            .Aggregate(
                new ListedPosts(await recall.Aggregate(new TimelinePosts(timelineId)).ToListAsync())
            )
            .ToListAsync();

    private static Task<OneOf<IReadOnlyList<ListedPost>, NoSuchTimeline>> Unknown(ListTimeline request)
        => Task.FromResult<OneOf<IReadOnlyList<ListedPost>, NoSuchTimeline>>(
            new NoSuchTimeline(request.TimelineId)
        );
}
