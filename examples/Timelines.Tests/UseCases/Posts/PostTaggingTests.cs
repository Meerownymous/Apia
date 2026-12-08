using Apia.Memory.Branch.Commit;
using Apia.Seeding;
using Apia;
using OneOf;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Timelines.UseCases;
using Xunit;

namespace Timelines.Tests.UseCases.Posts;

public sealed class PostTaggingTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_LabelsThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "Café Central")
        )
            .Plant(memory);
        await new PostTagging(memory.Branches())
            .Run(new(travel.OwnerId, postId, "coffee"));

        Assert.Equal(
            ["coffee"],
            (
                await memory.Aggregate(
                    new PostsAndLabelsQuery(
                        new TimelinePostsQuery(travel.TimelineId)
                    )
                )
                    .SingleAsync()
            ).Labels
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsAPostWithSeveralLabels(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "Café Central")
        )
            .Plant(memory);
        await new PostTagging(memory.Branches())
            .Run(new(travel.OwnerId, postId, "vienna"));
        await new PostTagging(memory.Branches())
            .Run(new(travel.OwnerId, postId, "coffee"));

        Assert.Equal(
            ["coffee", "vienna"],
            (
                await memory.Aggregate(
                    new PostsAndLabelsQuery(
                        new TimelinePostsQuery(travel.TimelineId)
                    )
                )
                    .SingleAsync()
            ).Labels
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_KeepsOneTag_WhenTheSameLabelComesAgain(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "Café Central")
        )
            .Plant(memory);
        await new PostTagging(memory.Branches())
            .Run(new(travel.OwnerId, postId, "coffee"));
        await new PostTagging(memory.Branches())
            .Run(new(travel.OwnerId, postId, "coffee"));

        Assert.Equal(
            ["coffee"],
            (
                await memory.Aggregate(
                    new PostsAndLabelsQuery(
                        new TimelinePostsQuery(travel.TimelineId)
                    )
                )
                    .SingleAsync()
            ).Labels
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_AnswersNoSuchPost_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "Mine")
        )
            .Plant(memory);

        Assert.True(
            await new OwnedUseCase<PostTagging.Wish, OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(
                memory,
                wish => wish.OwnerId,
                owned => new PostTagging(owned.Branches())
            )
                .Run(new(Guid.NewGuid(), postId, "stolen"))
                .Match(_ => false, _ => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_IsUnacceptable_WhenTheLabelIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "Mine")
        )
            .Plant(memory);

        Assert.True(
            await new PostTagging(memory.Branches())
                .Run(new(travel.OwnerId, postId, " "))
                .Match(_ => false, _ => false, _ => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_LeavesNoTag_WhenTheLabelIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "mine")
        )
            .Plant(memory);
        await new PostTagging(memory.Branches())
            .Run(new(travel.OwnerId, postId, " "));

        Assert.Empty(
            await memory.All<Tag>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Run_LeavesNoTag_WhenThePostBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new Seed<Timeline>(
            travel,
            new PostOfTimeline(postId, "mine")
        )
            .Plant(memory);
        await new OwnedUseCase<PostTagging.Wish, OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(
            memory,
            wish => wish.OwnerId,
            owned => new PostTagging(owned.Branches())
        )
            .Run(new(Guid.NewGuid(), postId, "city"));

        Assert.Empty(
            await memory.All<Tag>()
                .ToListAsync()
        );
    }
}
