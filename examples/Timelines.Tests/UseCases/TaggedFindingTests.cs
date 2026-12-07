using Timelines.Entities;
using Timelines.Tests.Backend;
using Timelines.Tests.Given;
using Timelines.UseCases.FindingTagged;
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
        var travel = await new GivenTimeline(memory, person, "Travel").Result();
        var recipes = await new GivenTimeline(memory, person, "Recipes").Result();
        var cafe = await new GivenPost(memory, clock, travel, PostKind.Place, "Café Central").Result();
        var cake = await new GivenPost(memory, clock, recipes, PostKind.Text, "Sachertorte").Result();
        await new GivenPost(memory, clock, recipes, PostKind.Text, "Soup").Result();
        await new GivenTag(memory, cafe, "vienna").Result();
        await new GivenTag(memory, cake, "vienna").Result();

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
        var clock = new StepClock();
        var mine = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        var theirs = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        await new GivenTag(memory, await new GivenPost(memory, clock, mine, PostKind.Text, "mine").Result(), "x").Result();
        await new GivenTag(memory, await new GivenPost(memory, clock, theirs, PostKind.Text, "theirs").Result(), "x").Result();

        Assert.Equal(
            ["mine"],
            (await new TaggedFinding(memory.Recall()).Run(new FindTagged(mine.OwnerId, "x")))
                .Select(listed => listed.Post.Content)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_FindsNothing_WhenNoPostCarriesTheLabel(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var timeline = await new GivenTimeline(memory, Guid.NewGuid(), "Travel").Result();
        await new GivenPost(memory, new StepClock(), timeline, PostKind.Text, "untagged").Result();

        Assert.Empty(await new TaggedFinding(memory.Recall()).Run(new FindTagged(timeline.OwnerId, "city")));
    }
}
