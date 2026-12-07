using Apia.Seeding;
using Timelines.Entities;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.TaggedFinding;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class TaggedFindingTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_FindsThePostsAcrossAllTimelinesOfThePerson(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var clock = new StepClock();
        var person = Guid.NewGuid();
        await new Scenario(
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new PostOfTimeline(clock.Moment(), "Café Central", new LabelsOfPost("vienna"))
            ),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Recipes"),
                new PostOfTimeline(clock.Moment(), "Sachertorte", new LabelsOfPost("vienna")),
                new PostOfTimeline(clock.Moment(), "Soup")
            )
        )
            .Plant(memory);

        Assert.Equal(
            ["Sachertorte", "Café Central"],
            (await new TaggedFinding(memory.Recall()).Run(new FindTagged(person, "vienna")))
                .Select(listed => listed.Post.Content)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_LeavesOutThePostsOfOtherPeople(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new Scenario(
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new PostOfTimeline("mine", new LabelsOfPost("x"))
            ),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel"),
                new PostOfTimeline("theirs", new LabelsOfPost("x"))
            )
        )
            .Plant(memory);

        Assert.Equal(
            ["mine"],
            (await new TaggedFinding(memory.Recall()).Run(new FindTagged(person, "x")))
                .Select(listed => listed.Post.Content)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_FindsNothing_WhenNoPostCarriesTheLabel(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(travel, new PostOfTimeline(postId, "untagged")).Plant(memory);

        Assert.Empty(await new TaggedFinding(memory.Recall()).Run(new FindTagged(travel.OwnerId, "city")));
    }
}
