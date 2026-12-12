using Apia;
using Apia.Query;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Likes.CountByPost;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Discussion.UseCases.Likes;

public sealed class LikeCountByPostTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesAndWarpsBundle))]
    public async Task Run_CountsTheLikesOfThePost(IFreshMemories memories, IWarps warps)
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
                warps,
                wish => wish.MemberId,
                discussion => new LikeCountByPost(discussion.Recall())
            ).Run(new(Guid.NewGuid(), postId))
                .Match(count => count, _ => -1)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesAndWarpsBundle))]
    public async Task Run_CountsTheLikesOfAPostForFollowers_WhenTheMemberFollowsItsAuthor(IFreshMemories memories, IWarps warps)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new Scenario(
            new Seed<Follow>(new(Guid.NewGuid(), adaId, graceId)),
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
                warps,
                wish => wish.MemberId,
                discussion => new LikeCountByPost(discussion.Recall())
            ).Run(new(adaId, postId))
                .Match(count => count, _ => -1)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesAndWarpsBundle))]
    public async Task Run_AnswersNoSuchPost_WhenThePostIsForTheFollowersOfAnAuthorTheMemberDoesNotFollow(IFreshMemories memories, IWarps warps)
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
                warps,
                wish => wish.MemberId,
                discussion => new LikeCountByPost(discussion.Recall())
            ).Run(new(Guid.NewGuid(), postId))
                .Match(_ => false, noSuchPost => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesAndWarpsBundle))]
    public async Task Run_AnswersNoSuchPost_WhenThereIsNone(IFreshMemories memories, IWarps warps) =>
        Assert.True(
            await memories.Memory()
                .ScopedUseCase(
                    warps,
                    wish => wish.MemberId,
                    discussion => new LikeCountByPost(discussion.Recall())
                ).Run(new(Guid.NewGuid(), Guid.NewGuid()))
                .Match(_ => false, noSuchPost => true)
        );
}
