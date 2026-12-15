using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Seeding;
using OneOf;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Liking;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Racing;
using SocialNetwork.Tests.Scenarios;
using SocialNetwork.UseCases;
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
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        await memory.ScopedUseCase(
            new EmptyWarps(),
            wish => wish.MemberId,
            discussion => new PostLiking(discussion.Memorizing())
        ).Run(new(graceId, postId));

        Assert.Equal(
            [(graceId, postId)],
            await memory.Entities<Like>()
                .All()
                .Select(like => (like.MemberId, like.PostId))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AddsTheLike_WhenTheMemberFollowsTheAuthorOfAPostForFollowers(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new Scenario(
            new Seed<Follow>(new(Guid.NewGuid(), adaId, graceId)),
            new GreetingPost(postId, graceId, Audience.Followers)
        ).Plant(memory);

        Assert.True(
            await memory.ScopedUseCase(
                new EmptyWarps(),
                wish => wish.MemberId,
                discussion => new PostLiking(discussion.Memorizing())
            ).Run(new(adaId, postId))
                .Match(like => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenThePostIsForTheFollowersOfAnAuthorTheMemberDoesNotFollow(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId, Guid.NewGuid(), Audience.Followers)
            .Plant(memory);

        Assert.True(
            await memory.ScopedUseCase(
                new EmptyWarps(),
                wish => wish.MemberId,
                discussion => new PostLiking(discussion.Memorizing())
            ).Run(new(Guid.NewGuid(), postId))
                .Match(_ => false, noSuchPost => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersAlreadyLiked_FromReadsByIdAlone(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        var liking = new AsMemory(
            memory.Recall(),
            new QuestionForbiddingMemorizing(
                memory.Memorizing()
            )
        ).ScopedUseCase(
            new EmptyWarps(),
            wish => wish.MemberId,
            discussion => new PostLiking(discussion.Memorizing())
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
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        var liking = memory.ScopedUseCase(
            new EmptyWarps(),
            wish => wish.MemberId,
            discussion => new PostLiking(discussion.Memorizing())
        );
        var wish = new PostLiking.Wish(Guid.NewGuid(), postId);
        await liking.Run(wish);
        await liking.Run(wish);

        Assert.Equal(
            1,
            await memory.Entities<Like>()
                .All()
                .CountAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersTheLike_WhenTheMemberLikesAnotherPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        var otherPostId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(postId),
            new GreetingPost(otherPostId)
        ).Plant(memory);
        var graceId = Guid.NewGuid();
        var liking = memory.ScopedUseCase(
            new EmptyWarps(),
            wish => wish.MemberId,
            discussion => new PostLiking(discussion.Memorizing())
        );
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
            await memories.Memory()
                .ScopedUseCase(
                    new EmptyWarps(),
                    wish => wish.MemberId,
                    discussion => new PostLiking(discussion.Memorizing())
                ).Run(new(Guid.NewGuid(), Guid.NewGuid()))
                .Match(_ => false, noSuchPost => true, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoLike_WhenThereIsNoPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await memory.ScopedUseCase(
            new EmptyWarps(),
            wish => wish.MemberId,
            discussion => new PostLiking(discussion.Memorizing())
        ).Run(new(Guid.NewGuid(), Guid.NewGuid()));

        Assert.Empty(
            await memory.Entities<Like>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersOneLike_WhenOneMemberRacesToLikeAPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        var likings = memory.Memorizing()
            .RacingUseCase(memorizing => ScopedLiking(memory.Recall(), memorizing));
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
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        var likings = memory.Memorizing()
            .RacingUseCase(memorizing => ScopedLiking(memory.Recall(), memorizing));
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

    /// <summary>The liking of a post in the recall and the memorizing, as the member who wishes it sees them.</summary>
    private static IUseCase<PostLiking.Wish, OneOf<Like, NoSuchPost, AlreadyLiked>> ScopedLiking(
        IRecall recall,
        IMemorizing memorizing
    ) =>
        new AsMemory(recall, memorizing)
            .ScopedUseCase(
                new EmptyWarps(),
                wish => wish.MemberId,
                discussion => new PostLiking(discussion.Memorizing())
            );
}
