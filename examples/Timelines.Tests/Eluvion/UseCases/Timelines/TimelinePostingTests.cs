using Apia;
using Apia.Memory.Branch;
using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.Refusal;
using Eluvion.UseCase;
using Timelines.Eluvion.UseCases;
using Timelines.Eluvion.UseCases.Timelines.Posting;
using Timelines.Tests.Memory;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.Eluvion.UseCases.Timelines;

public sealed class TimelinePostingTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_RemembersAPlaceAtTheMomentOfPosting(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(travel)
            .Plant(memory);
        await new TimelinePosting(memory.Memorizing(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
            .Yield(new(travel.OwnerId, travel.TimelineId, PostKind.Place, "Café Central, Vienna"));

        Assert.Equal(
            [(PostKind.Place, "Café Central, Vienna", new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))],
            await memory.Entities<Post>()
                .All()
                .Select(post => (post.Kind, post.Text, post.PostedAt))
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
                    owned => new TimelinePosting(owned.Memorizing(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
                ).Yield(new(Guid.NewGuid(), travel.TimelineId, PostKind.Text, "Not mine"))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_IsUnacceptable_WhenALinkIsNoWebAddress(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(travel)
            .Plant(memory);

        Assert.Equal<object>(
            new Unacceptable("A Link cannot be remembered from \"not a link\"."),
            (
                await new TimelinePosting(memory.Memorizing(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
                    .Yield(new(travel.OwnerId, travel.TimelineId, PostKind.Link, "not a link"))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_NamesTheMissingTimeline_BeforeTheUnacceptableText(IFreshMemories memories)
    {
        var timelineId = Guid.NewGuid();

        Assert.Equal<object>(
            new NoSuch<Guid>(timelineId),
            (
                await new TimelinePosting(
                    memories.Memory()
                        .Memorizing(),
                    () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc)
                ).Yield(new(Guid.NewGuid(), timelineId, PostKind.Link, "not a link"))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_KeepsNothing_WhenTheTextIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        await new PlantableEntity<Timeline>(travel)
            .Plant(memory);
        await new TimelinePosting(memory.Memorizing(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
            .Yield(new(travel.OwnerId, travel.TimelineId, PostKind.Text, " "));

        Assert.Empty(
            await memory.Entities<Post>()
                .All()
                .ToListAsync()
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
            new Conflict("The timeline changed in the meantime. Try again."),
            (
                await new TimelinePosting(
                    new CommitDelayingMemorizing(
                        memory.Memorizing(),
                        () => AssertMemory.Commits(() => memory.Commit(branch => branch.Delete<Timeline>(travel.TimelineId)))
                    ),
                    () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc)
                ).Yield(new(travel.OwnerId, travel.TimelineId, PostKind.Text, "Arrived"))
            ).Value
        );
    }
}
