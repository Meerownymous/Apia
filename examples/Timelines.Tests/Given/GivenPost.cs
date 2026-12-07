using Apia;
using Apia.Memory;
using Timelines.Clock;
using Timelines.Entities;
using Timelines.UseCases.Posting;

namespace Timelines.Tests.Given;

/// <summary>A post in the timeline, posted through the use case.</summary>
public sealed class GivenPost(IMemory memory, IClock clock, Timeline timeline, PostKind kind, string content)
    : IGiven<Post>
{
    public async Task<Post> Result()
        => await new TimelinePosting(memory.Branches(), clock)
                .Run(new PostToTimeline(timeline.OwnerId, timeline.TimelineId, kind, content))
        
            .Match(
                post => post,
                missing => throw new InvalidOperationException($"The timeline {missing.TimelineId} is missing."),
                unacceptable => throw new InvalidOperationException(unacceptable.Reason),
                stale => throw new InvalidOperationException("Posting went stale.")
            );
}
