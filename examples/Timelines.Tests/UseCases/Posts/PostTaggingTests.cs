using Apia;
using Apia.Memory.Branch.Commit;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Seeding;
using OneOf;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases.Posts;

public sealed class PostTaggingTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LabelsThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(postId, "Café Central")
        ).Plant(memory);
        await new PostTagging(memory.Memorizing())
            .Run(new(travel.OwnerId, postId, "coffee"));

        Assert.Equal(
            ["coffee"],
            (
                await memory.Recall()
                    .Aggregate(
                        new PostsAndLabelsQuery(
                            new PostsByTimelineQuery(travel.TimelineId)
                        )
                    ).SingleAsync()
            ).Labels
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsAPostWithSeveralLabels(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(postId, "Café Central")
        ).Plant(memory);
        await new PostTagging(memory.Memorizing())
            .Run(new(travel.OwnerId, postId, "vienna"));
        await new PostTagging(memory.Memorizing())
            .Run(new(travel.OwnerId, postId, "coffee"));

        Assert.Equal(
            ["coffee", "vienna"],
            (
                await memory.Recall()
                    .Aggregate(
                        new PostsAndLabelsQuery(
                            new PostsByTimelineQuery(travel.TimelineId)
                        )
                    ).SingleAsync()
            ).Labels
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsOneTag_WhenTheSameLabelComesAgain(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(postId, "Café Central")
        ).Plant(memory);
        await new PostTagging(memory.Memorizing())
            .Run(new(travel.OwnerId, postId, "coffee"));
        await new PostTagging(memory.Memorizing())
            .Run(new(travel.OwnerId, postId, "coffee"));

        Assert.Equal(
            ["coffee"],
            (
                await memory.Recall()
                    .Aggregate(
                        new PostsAndLabelsQuery(
                            new PostsByTimelineQuery(travel.TimelineId)
                        )
                    ).SingleAsync()
            ).Labels
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel"),
            new BelongingPost(postId, "Mine")
        ).Plant(memory);

        Assert.True(
            await memory.OwnedUseCase(
                wish => wish.OwnerId,
                owned => new PostTagging(owned.Memorizing())
            ).Run(new(Guid.NewGuid(), postId, "stolen"))
                .Match(_ => false, noSuchPost => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheLabelIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(postId, "Mine")
        ).Plant(memory);

        Assert.True(
            await new PostTagging(memory.Memorizing())
                .Run(new(travel.OwnerId, postId, " "))
                .Match(_ => false, _ => false, unacceptable => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoTag_WhenTheLabelIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new BelongingPost(postId, "mine")
        ).Plant(memory);
        await new PostTagging(memory.Memorizing())
            .Run(new(travel.OwnerId, postId, " "));

        Assert.Empty(
            await memory.Entities<Tag>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoTag_WhenThePostBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel"),
            new BelongingPost(postId, "mine")
        ).Plant(memory);
        await memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new PostTagging(owned.Memorizing())
        ).Run(new(Guid.NewGuid(), postId, "city"));

        Assert.Empty(
            await memory.Entities<Tag>()
                .All()
                .ToListAsync()
        );
    }
}
