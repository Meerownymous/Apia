using Apia;
using Timelines.Tests.Backend;
using Timelines.Tests.Given;
using Timelines.UseCases.CreatingTimeline;
using Timelines.UseCases.ListingTimelines;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class TimelineCreationTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_GivesThePersonTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new GivenTimeline(memory, person, "Travel").Result();

        Assert.Equal(
            ["Travel"],
            (await new OwnedTimelines(memory.Recall()).Run(new ListTimelines(person))).Select(t => t.Title)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_IsUnacceptable_WhenTheTitleIsBlank(IFreshMemories memories)
        => Assert.True(
            await new TimelineCreation(memories.Memory().Branches())
                .Run(new CreateTimeline(Guid.NewGuid(), "  "))
            
            .Match(_ => false, _ => true, _ => false)
        );
}
