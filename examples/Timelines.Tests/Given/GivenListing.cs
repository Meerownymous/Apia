using Apia;
using Apia.Memory;
using Timelines.Entities;
using Timelines.Query;
using Timelines.UseCases;
using Timelines.UseCases.ListingTimeline;

namespace Timelines.Tests.Given;

/// <summary>The posts of the timeline as its owner reads them through the use case.</summary>
public sealed class GivenListing(IMemory memory, Timeline timeline) : IGiven<IReadOnlyList<ListedPost>>
{
    public async Task<IReadOnlyList<ListedPost>> Result()
        => await new TimelineListing(memory.Recall()).Run(new ListTimeline(timeline.OwnerId, timeline.TimelineId))
            .Match(
                listed => listed,
                missing => throw new InvalidOperationException($"The timeline {missing.TimelineId} is missing.")
            );
}
