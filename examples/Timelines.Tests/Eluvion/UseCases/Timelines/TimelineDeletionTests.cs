using Apia;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.Refusal;
using Eluvion.UseCase;
using Timelines.Eluvion.UseCases;
using Timelines.Eluvion.UseCases.Timelines.Deletion;
using Timelines.Tests.Memory;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.Eluvion.UseCases.Timelines;

public sealed class TimelineDeletionTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_ForgetsTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost("Coast", new BelongingTags("sea", "sun")),
            new BelongingPost("Harbour", new BelongingTags("sea"))
        ).Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Yield(new(travel.OwnerId, travel.TimelineId));

        Assert.Empty(
            await memory.Entities<Timeline>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_ForgetsThePostsOfTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost("Coast", new BelongingTags("sea", "sun")),
            new BelongingPost("Harbour", new BelongingTags("sea"))
        ).Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Yield(new(travel.OwnerId, travel.TimelineId));

        Assert.Empty(
            await memory.Entities<Post>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_ForgetsTheTagsOfItsPosts(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost("Coast", new BelongingTags("sea", "sun")),
            new BelongingPost("Harbour", new BelongingTags("sea"))
        ).Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Yield(new(travel.OwnerId, travel.TimelineId));

        Assert.Empty(
            await memory.Entities<Tag>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_ForgetsTheImagesOfTheTimeline(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var imageId = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Timeline>(
                travel,
                new BelongingImagePost(Guid.NewGuid(), imageId, "Sunset")
            ),
            new JpegImage(imageId, travel.OwnerId, 1)
        ).Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Yield(new(travel.OwnerId, travel.TimelineId));

        Assert.False(
            await memory.Entities<IBlob<Image>>()
                .Entity(imageId)
                .Match(image => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_KeepsThePostsOfOtherTimelines(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new Scenario(
            new PlantableEntity<Timeline>(
                travel,
                new BelongingPost("Coast")
            ),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), travel.OwnerId, "Recipes"),
                new BelongingPost("Soup", new BelongingTags("winter"))
            )
        ).Plant(memory);
        await new TimelineDeletion(memory.Memorizing())
            .Yield(new(travel.OwnerId, travel.TimelineId));

        Assert.Equal(
            ["Soup"],
            await memory.Entities<Post>()
                .All()
                .Select(post => post.Text)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersNoSuch_WhenTheTimelineBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(travel)
            .Plant(memory);

        Assert.Equal<object>(
            new NoSuch<Guid>(travel.TimelineId),
            (
                await memory.OwnedUseCase(
                    wish => wish.OwnerId,
                    owned => new TimelineDeletion(owned.Memorizing())
                ).Yield(new(Guid.NewGuid(), travel.TimelineId))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersConflict_WhenTheTimelineIsDeletedMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(travel)
            .Plant(memory);

        Assert.Equal<object>(
            new Conflict("The timeline or its posts changed in the meantime. Try again."),
            (
                await new TimelineDeletion(
                    new CommitDelayingMemorizing(
                        memory.Memorizing(),
                        () => AssertMemory.Commits(() => memory.Commit(branch => branch.Delete<Timeline>(travel.TimelineId)))
                    )
                ).Yield(new(travel.OwnerId, travel.TimelineId))
            ).Value
        );
    }
}
