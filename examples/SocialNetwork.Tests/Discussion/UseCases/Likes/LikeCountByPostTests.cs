using Apia;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Likes.CountByPost;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.Tests.Memory;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Discussion.UseCases.Likes;

public sealed class LikeCountByPostTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_CountsTheLikesOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(
                postId,
                new BelongingLikes(3)
            ),
            new GreetingPost(
                Guid.NewGuid(),
                new BelongingLikes(2)
            )
        ).Plant(memory);

        Assert.Equal(
            3,
            await memory.ScopedUseCase(
                wish => wish.MemberId,
                discussion => new LikeCountByPost(discussion.Recall())
            ).Run(new(Guid.NewGuid(), postId))
                .Match(count => count, _ => -1)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_CountsTheLikesOfAPostForFollowers_WhenTheMemberFollowsItsAuthor(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Follow>(new(Guid.NewGuid(), adaId, graceId)),
            new GreetingPost(
                postId,
                graceId,
                Audience.Followers,
                new BelongingLikes(2)
            )
        ).Plant(memory);

        Assert.Equal(
            2,
            await memory.ScopedUseCase(
                wish => wish.MemberId,
                discussion => new LikeCountByPost(discussion.Recall())
            ).Run(new(adaId, postId))
                .Match(count => count, _ => -1)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenThePostIsForTheFollowersOfAnAuthorTheMemberDoesNotFollow(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(
            postId,
            Guid.NewGuid(),
            Audience.Followers,
            new BelongingLikes(2)
        ).Plant(memory);

        Assert.True(
            await memory.ScopedUseCase(
                wish => wish.MemberId,
                discussion => new LikeCountByPost(discussion.Recall())
            ).Run(new(Guid.NewGuid(), postId))
                .Match(_ => false, noSuchPost => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenThereIsNone(IFreshMemories memories) =>
        Assert.True(
            await memories.Memory()
                .ScopedUseCase(
                    wish => wish.MemberId,
                    discussion => new LikeCountByPost(discussion.Recall())
                ).Run(new(Guid.NewGuid(), Guid.NewGuid()))
                .Match(_ => false, noSuchPost => true)
        );
}
