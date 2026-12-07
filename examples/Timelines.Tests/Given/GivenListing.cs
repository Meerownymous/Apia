using Apia;
using Apia.Memory;
using Timelines.Entities;
using Timelines.Query;
using Timelines.UseCases.ListingTimeline;

namespace Timelines.Tests.Given;

/// <summary>The posts of the timeline as its owner reads them through the use case.</summary>
public sealed class GivenListing(IMemory memory, Timeline timeline) : IAsyncEnumerable<ListedPost>
{
    public async IAsyncEnumerator<ListedPost> GetAsyncEnumerator(CancellationToken cancellation = default)
    {
        foreach (var listed in await Listed())
            yield return listed;
    }

    private async Task<IReadOnlyList<ListedPost>> Listed() => await
        new TimelineListing(memory.Recall())
            .Run(new ListTimeline(timeline.OwnerId, timeline.TimelineId))
            .Match(
                listed => listed,
                missing => throw new InvalidOperationException($"The timeline {missing.TimelineId} is missing.")
            );
}
