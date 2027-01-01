using Apia;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.Refusal;
using Eluvion.UseCase;
using Timelines.Eluvion.UseCases;
using Timelines.Eluvion.UseCases.Posts.ByTimeline;
using Timelines.Tests.Memory;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.Eluvion.UseCases.Posts;

public sealed class PostsByTimelineTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_ListsThePostsNewestFirstWithTheirLabels(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "Coast", new BelongingTags("sun", "sea")),
            new BelongingPost(new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc), "Harbour")
        ).Plant(memory);

        Assert.Equal(
            ["Harbour: ", "Coast: sea, sun"],
            (
                await new PostsByTimeline(memory.Recall())
                    .Yield(new(travel.OwnerId, travel.TimelineId))
            ).Match(
                posts => posts.Select(post => $"{post.Text}: {string.Join(", ", post.Labels)}"),
                _ => []
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_TellsWhatAPostShows(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingImagePost(Guid.NewGuid(), Guid.NewGuid(), "Sunset")
        ).Plant(memory);

        Assert.Equal(
            ["Image"],
            (
                await new PostsByTimeline(memory.Recall())
                    .Yield(new(travel.OwnerId, travel.TimelineId))
            ).Match(posts => posts.Select(post => post.Kind), _ => [])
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
                    owned => new PostsByTimeline(owned.Recall())
                ).Yield(new(Guid.NewGuid(), travel.TimelineId))
            ).Value
        );
    }
}
