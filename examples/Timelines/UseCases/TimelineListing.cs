using Apia.Memory;
using OneOf;
using Timelines.Entities;
using Timelines.Query;

namespace Timelines.UseCases;

/// <summary>Lists the posts of a timeline of the person with their labels, newest first.</summary>
public sealed class TimelineListing(IRecall recall)
    : IUseCase<ListTimeline, OneOf<IReadOnlyList<ListedPost>, NoSuchTimeline>>
{
    public async Task<OneOf<IReadOnlyList<ListedPost>, NoSuchTimeline>> Run(ListTimeline request)
        => await (await recall.Vault<Timeline>().Entity(request.TimelineId))
            .Match(
                timeline => timeline.OwnerId == request.OwnerId
                    ? Listed(request.TimelineId)
                    : Unknown(request),
                _ => Unknown(request));

    private async Task<OneOf<IReadOnlyList<ListedPost>, NoSuchTimeline>> Listed(Guid timelineId)
        => await recall.Aggregate(
                new ListedPosts(await recall.Aggregate(new TimelinePosts(timelineId)).ToListAsync()))
            .ToListAsync();

    private static Task<OneOf<IReadOnlyList<ListedPost>, NoSuchTimeline>> Unknown(ListTimeline request)
        => Task.FromResult<OneOf<IReadOnlyList<ListedPost>, NoSuchTimeline>>(
            new NoSuchTimeline(request.TimelineId));
}
