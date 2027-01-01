using Apia;
using Apia.Test.Shared.Backends;
using Eluvion.Refusal;
using Eluvion.UseCase;
using Timelines.Eluvion.UseCases.Timelines.Creation;
using Timelines.Tests.Memory;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.Eluvion.UseCases.Timelines;

public sealed class TimelineCreationTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_KeepsTheTimelineUnderItsTitle(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ownerId = Guid.NewGuid();
        await new TimelineCreation(memory.Memorizing())
            .Yield(new(ownerId, "Travel"));

        Assert.Equal(
            [(ownerId, "Travel")],
            await memory.Entities<Timeline>()
                .All()
                .Select(timeline => (timeline.OwnerId, timeline.Title))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersTheIdOfTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var outcome = await new TimelineCreation(memory.Memorizing())
            .Yield(new(Guid.NewGuid(), "Travel"));

        Assert.Equal(
            await memory.Entities<Timeline>()
                .All()
                .Select(timeline => timeline.TimelineId)
                .SingleAsync(),
            outcome.Match(created => created.TimelineId, _ => Guid.Empty, _ => Guid.Empty)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_IsUnacceptable_WithoutATitle(IFreshMemories memories)
    {
        Assert.Equal<object>(
            new Unacceptable("A timeline needs a title."),
            (
                await new TimelineCreation(
                    memories.Memory()
                        .Memorizing()
                ).Yield(new(Guid.NewGuid(), " "))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_WritesNothing_WithoutATitle(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await new TimelineCreation(memory.Memorizing())
            .Yield(new(Guid.NewGuid(), " "));

        Assert.Empty(
            await memory.Entities<Timeline>()
                .All()
                .ToListAsync()
        );
    }
}
