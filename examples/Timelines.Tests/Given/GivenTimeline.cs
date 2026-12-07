using Apia;
using Apia.Memory;
using Timelines.Entities;
using Timelines.UseCases.CreatingTimeline;

namespace Timelines.Tests.Given;

/// <summary>A timeline of the person, created through the use case.</summary>
public sealed class GivenTimeline(IMemory memory, Guid ownerId, string title) : IGiven<Timeline>
{
    public async Task<Timeline> Result() => await
        new TimelineCreation(memory.Branches())
            .Run(new CreateTimeline(ownerId, title))
            .Match(
                timeline => timeline,
                unacceptable => throw new InvalidOperationException(unacceptable.Reason),
                stale => throw new InvalidOperationException("Creating the timeline went stale.")
            );
}
