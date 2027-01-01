using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Feed;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.Tests.Memory;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Discussion.UseCases.Posts;

public sealed class FeedByMemberTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsThePostsOfEveryoneTheMemberFollows_NewestFirst(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        var linusId = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Follow>(new(Guid.NewGuid(), adaId, graceId)),
            new PlantableEntity<Follow>(new(Guid.NewGuid(), adaId, linusId))
        ).Plant(memory);
        await new Scenario(
            new PlantableEntity<Post>(
                new(
                    Guid.NewGuid(),
                    graceId,
                    "oldest",
                    new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
                    Audience.Everyone
                )
            ),
            new PlantableEntity<Post>(
                new(
                    Guid.NewGuid(),
                    graceId,
                    "newest",
                    new DateTime(2026, 1, 3, 12, 0, 0, DateTimeKind.Utc),
                    Audience.Everyone
                )
            ),
            new PlantableEntity<Post>(
                new(
                    Guid.NewGuid(),
                    linusId,
                    "between",
                    new DateTime(2026, 1, 2, 12, 0, 0, DateTimeKind.Utc),
                    Audience.Everyone
                )
            )
        ).Plant(memory);

        Assert.Equal(
            ["newest", "between", "oldest"],
            (
                await memory.ScopedUseCase(
                    wish => wish.MemberId,
                    discussion => new FeedByMember(discussion.Recall())
                ).Run(new(adaId))
            ).Select(post => post.Text)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsThePostWithItsAuthorItsTextAndItsTime(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var noon = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var adaId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new PlantableEntity<Follow>(new(Guid.NewGuid(), adaId, graceId))
            .Plant(memory);
        await new PlantableEntity<Post>(new(postId, graceId, "Hello", noon, Audience.Everyone))
            .Plant(memory);

        Assert.Equal(
            [new FeedByMember.AuthoredText(postId, graceId, "Hello", noon)],
            await memory.ScopedUseCase(
                wish => wish.MemberId,
                discussion => new FeedByMember(discussion.Recall())
            ).Run(new(adaId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesOutThePostsOfEveryoneElse(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var noon = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var adaId = Guid.NewGuid();
        var followerId = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Follow>(new(Guid.NewGuid(), adaId, Guid.NewGuid())),
            new PlantableEntity<Follow>(new(Guid.NewGuid(), followerId, adaId))
        ).Plant(memory);
        await new Scenario(
            new PlantableEntity<Post>(new(Guid.NewGuid(), adaId, "by the member", noon, Audience.Everyone)),
            new PlantableEntity<Post>(new(Guid.NewGuid(), followerId, "by a follower", noon, Audience.Everyone)),
            new PlantableEntity<Post>(new(Guid.NewGuid(), Guid.NewGuid(), "by a stranger", noon, Audience.Everyone))
        ).Plant(memory);

        Assert.Empty(
            await memory.ScopedUseCase(
                wish => wish.MemberId,
                discussion => new FeedByMember(discussion.Recall())
            ).Run(new(adaId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsAPostForFollowers_WhenTheMemberFollowsItsAuthor(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new PlantableEntity<Follow>(new(Guid.NewGuid(), adaId, graceId))
            .Plant(memory);
        await new GreetingPost(postId, graceId, Audience.Followers)
            .Plant(memory);

        Assert.Equal(
            [postId],
            (
                await memory.ScopedUseCase(
                    wish => wish.MemberId,
                    discussion => new FeedByMember(discussion.Recall())
                ).Run(new(adaId))
            ).Select(post => post.PostId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsNothing_WhenTheMemberFollowsNobody(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await new GreetingPost(Guid.NewGuid())
            .Plant(memory);

        Assert.Empty(
            await memory.ScopedUseCase(
                wish => wish.MemberId,
                discussion => new FeedByMember(discussion.Recall())
            ).Run(new(Guid.NewGuid()))
        );
    }
}
