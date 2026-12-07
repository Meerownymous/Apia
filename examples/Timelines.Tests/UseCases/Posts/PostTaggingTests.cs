using Apia;
using Apia.Seeding;
using Xunit;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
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
                    new PostsWithLabelsQuery(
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
                    new PostsWithLabelsQuery(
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
                    new PostsWithLabelsQuery(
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
            await new PostTagging(memory.Branches())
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
}
