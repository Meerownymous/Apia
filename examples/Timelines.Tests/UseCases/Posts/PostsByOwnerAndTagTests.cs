using Apia.Test.Shared.Seeding;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases.Posts;

public sealed class PostsByOwnerAndTagTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_FindsThePostsAcrossAllTimelinesOfThePerson(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new Scenario(
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingPost(
                    new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                    "Café Central",
                    new BelongingTags("vienna")
                )
            ),
            new Seed<Timeline>(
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
        )
            .Plant(memory);

        Assert.Equal(
            ["Sachertorte", "Café Central"],
            (
                await new PostsByOwnerAndTag(memory.Recall())
                    .Run(new(person, "vienna"))
            )
                .Select(listed => listed.Post.Content)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesOutThePostsOfOtherPeople(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new Scenario(
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new BelongingPost(
                    "mine",
                    new BelongingTags("x")
                )
            ),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel"),
                new BelongingPost(
                    "theirs",
                    new BelongingTags("x")
                )
            )
        )
            .Plant(memory);

        Assert.Equal(
            ["mine"],
            (
                await new PostsByOwnerAndTag(memory.Recall())
                    .Run(new(person, "x"))
            )
                .Select(listed => listed.Post.Content)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_FindsNothing_WhenNoPostCarriesTheLabel(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(postId, "untagged")
        )
            .Plant(memory);

        Assert.Empty(
            await new PostsByOwnerAndTag(memory.Recall())
                .Run(new(travel.OwnerId, "city"))
        );
    }
}
