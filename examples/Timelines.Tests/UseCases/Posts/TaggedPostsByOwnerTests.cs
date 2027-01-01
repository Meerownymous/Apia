using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Timelines.Tests.Memory;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Posts.TaggedByOwner;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases.Posts;

public sealed class TaggedPostsByOwnerTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_FindsThePostsAcrossAllTimelinesOfThePerson(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingPost(
                    new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                    "Café Central",
                    new BelongingTags("vienna")
                )
            ),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Recipes"),
                new BelongingPost(
                    new DateTime(2026, 1, 1, 12, 2, 0, DateTimeKind.Utc),
                    "Sachertorte",
                    new BelongingTags("vienna")
                ),
                new BelongingPost(
                    new DateTime(2026, 1, 1, 12, 3, 0, DateTimeKind.Utc),
                    "Soup"
                )
            )
        ).Plant(memory);

        Assert.Equal(
            ["Sachertorte", "Café Central"],
            (
                await new TaggedPostsByOwner(memory.Recall())
                    .Run(new(person, "vienna"))
            ).Select(listed => listed.Post.Text)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesOutThePostsOfOtherPeople(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingPost(
                    "mine",
                    new BelongingTags("x")
                )
            ),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel"),
                new BelongingPost(
                    "theirs",
                    new BelongingTags("x")
                )
            )
        ).Plant(memory);

        Assert.Equal(
            ["mine"],
            (
                await new TaggedPostsByOwner(memory.Recall())
                    .Run(new(person, "x"))
            ).Select(listed => listed.Post.Text)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_NamesTheKindOfThePost_WhenItShowsNoImageAndNoVideo(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(
                Guid.NewGuid(),
                "Vienna",
                new BelongingTags("city")
            )
        ).Plant(memory);

        Assert.Equal(
            ["Text"],
            (
                await new TaggedPostsByOwner(memory.Recall())
                    .Run(new(travel.OwnerId, "city"))
            ).Select(found => found.Post.Kind)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_FindsNothing_WhenNoPostCarriesTheLabel(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(Guid.NewGuid(), "untagged")
        ).Plant(memory);

        Assert.Empty(
            await new TaggedPostsByOwner(memory.Recall())
                .Run(new(travel.OwnerId, "city"))
        );
    }
}
