using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.UseCase;
using Timelines.Eluvion.UseCases.Posts.TaggedByOwner;
using Timelines.Tests.Memory;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.Eluvion.UseCases.Posts;

public sealed class TaggedPostsByOwnerTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_FindsTheTaggedPostsAcrossTimelines(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ownerId = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), ownerId, "Travel"),
                new BelongingPost(new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), "Coast", new BelongingTags("sea")),
                new BelongingPost("Mountain", new BelongingTags("snow"))
            ),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), ownerId, "Recipes"),
                new BelongingPost(new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc), "Fish soup", new BelongingTags("sea"))
            ),
            new PlantableEntity<Timeline>(
                new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel"),
                new BelongingPost("Harbour", new BelongingTags("sea"))
            )
        ).Plant(memory);

        Assert.Equal(
            ["Fish soup", "Coast"],
            (
                await new TaggedPostsByOwner(memory.Recall())
                    .Yield(new(ownerId, "sea"))
            ).Select(post => post.Text)
        );
    }
}
