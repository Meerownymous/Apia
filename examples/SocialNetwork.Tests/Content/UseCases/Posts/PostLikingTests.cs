using Apia;
using Apia.Test.Shared.Seeding;
using SocialNetwork.Content.UseCases.Likes;
using SocialNetwork.Content.UseCases.Posts.LikeCount;
using SocialNetwork.Content.UseCases.Posts.Liking;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Branches;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Content.UseCases.Posts;

public sealed class PostLikingTests
{
    private const int ROUNDS = 20;
    private const int RACERS = 8;

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AddsALikeToThePost(IFreshMemories memories)
    {
        var content = memories.Content();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(content);
        await new PostLiking(content.Branches())
            .Run(new(Guid.NewGuid(), postId));

        Assert.Equal(
            1,
            await new LikeCountByPost(content.Recall())
                .Run(new(postId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersAlreadyLiked_WhenTheMemberLikesThePostAgain(IFreshMemories memories)
    {
        var content = memories.Content();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(content);
        var liking = new PostLiking(
            new QueryForbiddingBranches(
                content.Branches()
            )
        );
        var wish = new PostLiking.Wish(Guid.NewGuid(), postId);
        await liking.Run(wish);

        Assert.True(
            await liking.Run(wish)
                .Match(_ => false, _ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsOneLike_WhenTheMemberLikesThePostAgain(IFreshMemories memories)
    {
        var content = memories.Content();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(content);
        var liking = new PostLiking(content.Branches());
        var wish = new PostLiking.Wish(Guid.NewGuid(), postId);
        await liking.Run(wish);
        await liking.Run(wish);

        Assert.Equal(
            1,
            await new LikeCountByPost(content.Recall())
                .Run(new(postId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LetsOneMemberLikeSeveralPosts(IFreshMemories memories)
    {
        var content = memories.Content();
        var postId = Guid.NewGuid();
        var otherPostId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(postId),
            new GreetingPost(otherPostId)
        )
            .Plant(content);
        var graceId = Guid.NewGuid();
        var liking = new PostLiking(content.Branches());
        await liking.Run(new(graceId, postId));

        Assert.True(
            await liking.Run(new(graceId, otherPostId))
                .Match(_ => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenThereIsNone(IFreshMemories memories) =>
        Assert.True(
            await new PostLiking(
                memories.Content()
                    .Branches()
            )
                .Run(new(Guid.NewGuid(), Guid.NewGuid()))
                .Match(_ => false, _ => true, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoLike_WhenThereIsNoPost(IFreshMemories memories)
    {
        var content = memories.Content();
        await new PostLiking(content.Branches())
            .Run(new(Guid.NewGuid(), Guid.NewGuid()));

        Assert.Empty(
            await content.All<Like>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AddsOneLike_WhenOneMemberRacesToLikeAPost(IFreshMemories memories)
    {
        var content = memories.Content();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(content);
        var likeCounts = new List<int>();
        foreach (var _ in Enumerable.Range(0, ROUNDS))
        {
            var liking = new PostLiking(
                new CommitGatheringBranches(content.Branches(), RACERS)
            );
            var wish = new PostLiking.Wish(Guid.NewGuid(), postId);
            var outcomes = await Task.WhenAll(
                Enumerable.Range(0, RACERS)
                    .Select(_ =>
                        Task.Run(() => liking.Run(wish))
                    )
            );
            likeCounts.Add(
                outcomes.Count(outcome => outcome.Match(_ => true, _ => false, _ => false))
            );
        }

        Assert.Equal([1], likeCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AddsTheLikeOfEveryone_WhenManyLikeAPostAtOnce(IFreshMemories memories)
    {
        var content = memories.Content();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(content);
        var likeCounts = new List<int>();
        foreach (var _ in Enumerable.Range(0, ROUNDS))
        {
            var liking = new PostLiking(
                new CommitGatheringBranches(content.Branches(), RACERS)
            );
            var outcomes = await Task.WhenAll(
                Enumerable.Range(0, RACERS)
                    .Select(_ =>
                        Task.Run(() => liking.Run(new(Guid.NewGuid(), postId)))
                    )
            );
            likeCounts.Add(
                outcomes.Count(outcome => outcome.Match(_ => true, _ => false, _ => false))
            );
        }

        Assert.Equal([RACERS], likeCounts.Distinct());
    }
}
