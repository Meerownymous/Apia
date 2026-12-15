using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts.Liking;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Racing;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Discussion.UseCases.Posts;

public sealed class PostLikingTests
{
    private const int ROUNDS = 20;
    private const int RACERS = 8;

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AddsTheLikeOfTheMemberToThePost(IFreshMemories memories)
    {
        var discussion = new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes());
        var postId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(discussion);
        await new PostLiking(discussion.Memorizing())
            .Run(new(graceId, postId));

        Assert.Equal(
            [(graceId, postId)],
            await discussion.Entities<Like>()
                .All()
                .Select(like => (like.MemberId, like.PostId))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersAlreadyLiked_FromReadsByIdAlone(IFreshMemories memories)
    {
        var discussion = new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes());
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(discussion);
        var liking = new PostLiking(
            new QuestionForbiddingMemorizing(
                discussion.Memorizing()
            )
        );
        var wish = new PostLiking.Wish(Guid.NewGuid(), postId);
        await liking.Run(wish);

        Assert.True(
            await liking.Run(wish)
                .Match(_ => false, _ => false, alreadyLiked => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsOneLike_WhenTheMemberLikesThePostAgain(IFreshMemories memories)
    {
        var discussion = new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes());
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(discussion);
        var liking = new PostLiking(discussion.Memorizing());
        var wish = new PostLiking.Wish(Guid.NewGuid(), postId);
        await liking.Run(wish);
        await liking.Run(wish);

        Assert.Equal(
            1,
            await discussion.Entities<Like>()
                .All()
                .CountAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersTheLike_WhenTheMemberLikesAnotherPost(IFreshMemories memories)
    {
        var discussion = new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes());
        var postId = Guid.NewGuid();
        var otherPostId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(postId),
            new GreetingPost(otherPostId)
        ).Plant(discussion);
        var graceId = Guid.NewGuid();
        var liking = new PostLiking(discussion.Memorizing());
        await liking.Run(new(graceId, postId));

        Assert.True(
            await liking.Run(new(graceId, otherPostId))
                .Match(like => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenThereIsNone(IFreshMemories memories) =>
        Assert.True(
            await new PostLiking(
                new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes())
                    .Memorizing()
            ).Run(new(Guid.NewGuid(), Guid.NewGuid()))
                .Match(_ => false, noSuchPost => true, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoLike_WhenThereIsNoPost(IFreshMemories memories)
    {
        var discussion = new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes());
        await new PostLiking(discussion.Memorizing())
            .Run(new(Guid.NewGuid(), Guid.NewGuid()));

        Assert.Empty(
            await discussion.Entities<Like>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersOneLike_WhenOneMemberRacesToLikeAPost(IFreshMemories memories)
    {
        var discussion = new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes());
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(discussion);
        var likings = discussion.Memorizing()
            .RacingUseCase(memorizing => new PostLiking(memorizing));
        var likeCounts = new List<int>();
        foreach (var _ in Enumerable.Range(0, ROUNDS))
        {
            likeCounts.Add(
                (
                    await likings.Run(
                        Enumerable.Repeat(
                            new PostLiking.Wish(Guid.NewGuid(), postId),
                            RACERS
                        ).ToList()
                    )
                ).Count(outcome => outcome.Match(like => true, _ => false, _ => false))
            );
        }

        Assert.Equal([1], likeCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersEveryLike_WhenManyLikeAPostAtOnce(IFreshMemories memories)
    {
        var discussion = new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes());
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(discussion);
        var likings = discussion.Memorizing()
            .RacingUseCase(memorizing => new PostLiking(memorizing));
        var likeCounts = new List<int>();
        foreach (var _ in Enumerable.Range(0, ROUNDS))
        {
            likeCounts.Add(
                (
                    await likings.Run(
                        Enumerable.Range(0, RACERS)
                            .Select(_ => new PostLiking.Wish(Guid.NewGuid(), postId))
                            .ToList()
                    )
                ).Count(outcome => outcome.Match(like => true, _ => false, _ => false))
            );
        }

        Assert.Equal([RACERS], likeCounts.Distinct());
    }
}
