using Apia;
using Xunit;
using Timelines.Tests.Backend;
using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.Posting;

namespace Timelines.Tests.UseCases.Timelines;

public sealed class TimelineCreationTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_GivesThePersonTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new TimelineCreation(memory.Branches())
            .Run(new(person, "Travel"));

        Assert.Equal(
            ["Travel"],
            (
                await new TimelinesByOwner(memory.Recall())
                    .Run(new(person))
            )
                .Select(t => t.Title)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_IsUnacceptable_WhenTheTitleIsBlank(IFreshMemories memories) =>
        Assert.True(
            await new TimelineCreation(
                memories.Memory()
                    .Branches()
            )
                .Run(new(Guid.NewGuid(), "  "))
                .Match(_ => false, _ => true, _ => false)
        );
}
