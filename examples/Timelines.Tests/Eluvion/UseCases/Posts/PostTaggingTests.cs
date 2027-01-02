using Apia;
using Apia.Memory.Branch;
using Apia.Query;
using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.UseCase;
using Replycate;
using Timelines.Eluvion.UseCases;
using Timelines.Eluvion.UseCases.Posts.Tagging;
using Timelines.Tests.Memory;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.Eluvion.UseCases.Posts;

public sealed class PostTaggingTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_KeepsOneTag_WhenTheSameLabelComesAgain(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(postId, "Café Central")
        ).Plant(memory);
        var tagging = new PostTagging(memory.Memorizing());
        await tagging.Yield(new(travel.OwnerId, postId, "coffee"));
        await tagging.Yield(new(travel.OwnerId, postId, "coffee"));

        Assert.Equal(
            [(postId, "coffee")],
            await memory.Entities<Tag>()
                .All()
                .Select(tag => (tag.PostId, tag.Label))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_IsUnacceptable_WithoutALabel(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(postId, "Café Central")
        ).Plant(memory);

        Assert.Equal<object>(
            new Unacceptable("A tag needs a label."),
            (
                await new PostTagging(memory.Memorizing())
                    .Yield(new(travel.OwnerId, postId, " "))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersNoSuch_WhenThePostBelongsToSomeoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(postId, "Mine")
        ).Plant(memory);

        Assert.Equal<object>(
            new NoSuch<Guid>(postId),
            (
                await memory.OwnedUseCase(
                    wish => wish.OwnerId,
                    owned => new PostTagging(owned.Memorizing())
                ).Yield(new(Guid.NewGuid(), postId, "stolen"))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersNoSuch_WhenThePostIsDeletedMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var postId = Guid.NewGuid();
        await new PlantableEntity<Timeline>(
            travel,
            new BelongingPost(postId, "Café Central")
        ).Plant(memory);

        Assert.Equal<object>(
            new NoSuch<Guid>(postId),
            (
                await new PostTagging(
                    new CommitDelayingMemorizing(
                        memory.Memorizing(),
                        () => AssertMemory.Commits(() => memory.Commit(branch => branch.Delete<Post>(postId)))
                    )
                ).Yield(new(travel.OwnerId, postId, "coffee"))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_TagsThePostInTheNextAttempt_WhenAnotherChangeComesFirst(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var post = new Post(
            Guid.NewGuid(),
            travel.TimelineId,
            travel.OwnerId,
            PostKind.Place,
            "Café Central",
            new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc)
        );
        await new Scenario(
            new PlantableEntity<Timeline>(travel),
            new PlantableEntity<Post>(post)
        ).Plant(memory);
        var delays = new Queue<Func<Task>>(
            [
                () => AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post with { Text = "Café Central, Vienna" }))),
                () => Task.CompletedTask
            ]
        );
        await new PostTagging(
            new CommitDelayingMemorizing(
                memory.Memorizing(),
                () => delays.Dequeue()()
            )
        ).Yield(new(travel.OwnerId, post.PostId, "coffee"));

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(new CountQuery<Tag>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersConflict_WhenAnotherChangeComesFirstInEachAttempt(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var post = new Post(
            Guid.NewGuid(),
            travel.TimelineId,
            travel.OwnerId,
            PostKind.Place,
            "Café Central",
            new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc)
        );
        await new Scenario(
            new PlantableEntity<Timeline>(travel),
            new PlantableEntity<Post>(post)
        ).Plant(memory);

        Assert.Equal<object>(
            new Conflict("The post changed in the meantime. Try again."),
            (
                await new PostTagging(
                    new CommitDelayingMemorizing(
                        memory.Memorizing(),
                        () => AssertMemory.Commits(() => memory.Commit(branch => branch.Save(post with { Text = $"{Guid.NewGuid()}" })))
                    )
                ).Yield(new(travel.OwnerId, post.PostId, "coffee"))
            ).Value
        );
    }
}
