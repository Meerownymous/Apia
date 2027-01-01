using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.UseCase;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Eluvion.Discussion.UseCases.Posts.Feed;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.Tests.Memory;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Eluvion.Discussion.UseCases.Posts;

public sealed class FeedByMemberTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_ListsThePostsOfEveryoneTheMemberFollows_NewestFirst(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        var bobId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Follow>(new Follow(Guid.NewGuid(), adaId, bobId)),
            new PlantableEntity<Follow>(new Follow(Guid.NewGuid(), adaId, graceId)),
            new PlantableEntity<Post>(
                new Post(Guid.NewGuid(), bobId, "older", new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc), Audience.Everyone)
            ),
            new PlantableEntity<Post>(
                new Post(Guid.NewGuid(), graceId, "newer", new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc), Audience.Everyone)
            ),
            new GreetingPost(Guid.NewGuid())
        ).Plant(memory);

        Assert.Equal(
            ["newer", "older"],
            (
                await new FeedByMember(memory.Recall())
                    .Yield(new(adaId))
            ).Select(post => post.Text)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_LeavesOutThePostsOfFollowers(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        var bobId = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Follow>(new Follow(Guid.NewGuid(), bobId, adaId)),
            new GreetingPost(Guid.NewGuid(), bobId, Audience.Everyone)
        ).Plant(memory);

        Assert.Empty(
            await new FeedByMember(memory.Recall())
                .Yield(new(adaId))
        );
    }
}
