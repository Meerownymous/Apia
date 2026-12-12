using Apia;
using Apia.Memory.Branch.Commit;
using Apia.Test.Shared.Seeding;
using OneOf;
using Timelines.Tests.Backend;
using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.Posting;
using Xunit;

namespace Timelines.Tests.UseCases.Timelines;

public sealed class TimelinePostingTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemembersAPlace(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await new TimelinePosting(memory.Branches(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
            .Run(new(travel.OwnerId, travel.TimelineId, PostKind.Place, "Café Central, Vienna"));

        Assert.Equal(
            (PostKind.Place, "Café Central, Vienna"),
            await memory.Aggregate(
                new PostsAndLabelsQuery(
                    new PostsByTimelineQuery(travel.TimelineId)
                )
            )
                .Select(listed => (listed.Post.Kind, listed.Post.Content))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemembersALink(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await new TimelinePosting(memory.Branches(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
            .Run(new(travel.OwnerId, travel.TimelineId, PostKind.Link, "https://example.org/article"));

        Assert.Equal(
            (PostKind.Link, "https://example.org/article"),
            await memory.Aggregate(
                new PostsAndLabelsQuery(
                    new PostsByTimelineQuery(travel.TimelineId)
                )
            )
                .Select(listed => (listed.Post.Kind, listed.Post.Content))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemembersAText(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await new TimelinePosting(memory.Branches(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
            .Run(new(travel.OwnerId, travel.TimelineId, PostKind.Text, "Two eggs, one pinch of salt"));

        Assert.Equal(
            (PostKind.Text, "Two eggs, one pinch of salt"),
            await memory.Aggregate(
                new PostsAndLabelsQuery(
                    new PostsByTimelineQuery(travel.TimelineId)
                )
            )
                .Select(listed => (listed.Post.Kind, listed.Post.Content))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheMomentOfPosting_OnEveryBackend(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await new TimelinePosting(memory.Branches(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
            .Run(new(travel.OwnerId, travel.TimelineId, PostKind.Text, "Arrived"));

        Assert.Equal(
            new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            (
                await memory.Aggregate(
                    new PostsAndLabelsQuery(
                        new PostsByTimelineQuery(travel.TimelineId)
                    )
                )
                    .SingleAsync()
            ).Post.PostedAt
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenAnImageComesWithoutItsPicture(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await new TimelinePosting(memory.Branches(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
                .Run(new(travel.OwnerId, travel.TimelineId, PostKind.Image, "Vienna at night"))
                .Match(_ => false, _ => false, unacceptable => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenALinkIsNoWebAddress(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await new TimelinePosting(memory.Branches(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
                .Run(new(travel.OwnerId, travel.TimelineId, PostKind.Link, "not an address"))
                .Match(_ => false, _ => false, unacceptable => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenALinkUsesAnotherScheme(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await new TimelinePosting(memory.Branches(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
                .Run(new(travel.OwnerId, travel.TimelineId, PostKind.Link, "ftp://example.org/file"))
                .Match(_ => false, _ => false, unacceptable => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenATextIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await new TimelinePosting(memory.Branches(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
                .Run(new(travel.OwnerId, travel.TimelineId, PostKind.Text, "   "))
                .Match(_ => false, _ => false, unacceptable => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenAPlaceIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await new TimelinePosting(memory.Branches(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
                .Run(new(travel.OwnerId, travel.TimelineId, PostKind.Place, ""))
                .Match(_ => false, _ => false, unacceptable => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchTimeline_WhenItBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);

        Assert.True(
            await memory.OwnedUseCase(
                wish => wish.OwnerId,
                owned => new TimelinePosting(owned.Branches(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
            )
                .Run(new(Guid.NewGuid(), travel.TimelineId, PostKind.Text, "Not mine"))
                .Match(_ => false, noSuchTimeline => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchTimeline_WhenTheTimelineIsUnknown(IFreshMemories memories) =>
        Assert.True(
            await new TimelinePosting(
                memories.Memory()
                    .Branches(),
                () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc)
            )
                .Run(new(Guid.NewGuid(), Guid.NewGuid(), PostKind.Text, "Nowhere"))
                .Match(_ => false, noSuchTimeline => true, _ => false, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoPost_WhenTheTextIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await new TimelinePosting(memory.Branches(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
            .Run(new(travel.OwnerId, travel.TimelineId, PostKind.Text, " "));

        Assert.Empty(
            await memory.All<Post>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoPost_WhenTheTimelineBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Seed<Timeline>(travel)
            .Plant(memory);
        await memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new TimelinePosting(owned.Branches(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
        )
            .Run(new(Guid.NewGuid(), travel.TimelineId, PostKind.Text, "theirs"));

        Assert.Empty(
            await memory.All<Post>()
                .ToListAsync()
        );
    }
}
