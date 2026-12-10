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
    [ClassData(typeof(Backends))]
    public async Task Run_FindsThePostsAcrossAllTimelinesOfThePerson(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new Scenario(
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new PostOfTimeline(
                    new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                    "Café Central",
                    new LabelsOfPost("vienna")
                )
            ),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Recipes"),
                new PostOfTimeline(
                    new DateTime(2026, 1, 1, 12, 2, 0, DateTimeKind.Utc),
                    "Sachertorte",
                    new LabelsOfPost("vienna")
                ),
                new PostOfTimeline(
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
    [ClassData(typeof(Backends))]
    public async Task Run_LeavesOutThePostsOfOtherPeople(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var person = Guid.NewGuid();
        await new Scenario(
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), person, "Travel"),
                new PostOfTimeline(
                    "mine",
                    new LabelsOfPost("x")
                )
            ),
            new Seed<Timeline>(
                new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel"),
                new PostOfTimeline(
                    "theirs",
                    new LabelsOfPost("x")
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
    [ClassData(typeof(Backends))]
    public async Task Run_FindsNothing_WhenNoPostCarriesTheLabel(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "untagged")
        )
            .Plant(memory);

        Assert.Empty(
            await new PostsByOwnerAndTag(memory.Recall())
                .Run(new(travel.OwnerId, "city"))
        );
    }
}
